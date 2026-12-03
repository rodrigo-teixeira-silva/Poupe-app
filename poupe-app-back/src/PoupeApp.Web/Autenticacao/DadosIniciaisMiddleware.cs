using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.Extensions.Caching.Memory;
using PoupeApp.Application.Common.Exceptions;
using PoupeApp.Application.Usuarios;

namespace PoupeApp.Web.Autenticacao;

// Na primeira requisição autenticada de cada usuário, cria a configuração e as categorias padrão
// (se ainda não existirem). O resultado fica em cache para não consultar o banco a cada requisição.
//
// Concorrência: o app faz várias chamadas em paralelo ao abrir. Para não criar os dados iniciais
// várias vezes, as chamadas do mesmo usuário esperam a primeira terminar (uma trava por usuário).
// Se outra instância da API inicializar ao mesmo tempo, o índice único do banco recusa a duplicata
// (ConflictException), o que aqui significa apenas "já inicializado".
public class DadosIniciaisMiddleware(RequestDelegate next)
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Travas = new();

    public async Task InvokeAsync(HttpContext context, IMemoryCache cache, IServiceScopeFactory scopes)
    {
        var usuarioId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (usuarioId is not null && !cache.TryGetValue(Chave(usuarioId), out _))
        {
            var trava = Travas.GetOrAdd(usuarioId, _ => new SemaphoreSlim(1, 1));
            await trava.WaitAsync(context.RequestAborted);
            try
            {
                if (!cache.TryGetValue(Chave(usuarioId), out _))
                {
                    await GarantirEmEscopoProprioAsync(scopes, context.RequestAborted);
                    cache.Set(Chave(usuarioId), true, TimeSpan.FromHours(12));
                }
            }
            finally
            {
                trava.Release();
            }
        }

        await next(context);
    }

    // Escopo (e DbContext) próprios: se a gravação falhar, não deixa entidades pendentes no contexto da requisição
    private static async Task GarantirEmEscopoProprioAsync(IServiceScopeFactory scopes, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        try
        {
            await scope.ServiceProvider.GetRequiredService<IDadosIniciaisService>().GarantirAsync(cancellationToken);
        }
        catch (ConflictException)
        {
            // Outra instância da API criou os dados iniciais ao mesmo tempo: nada a fazer
        }
    }

    private static string Chave(string usuarioId) => $"dados-iniciais:{usuarioId}";
}
