using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Application.Usuarios;
using PoupeApp.Infra.Persistence;
using PoupeApp.Infra.Persistence.Repositories;

namespace PoupeApp.Tests.Apoio;

// Usuário "logado" nos testes que usam o AppDbContext direto (sem a API)
public sealed class UsuarioFixo(string? id) : IUsuarioAtual
{
    public string? Id { get; set; } = id;
}

// Relógio com data fixa, para testar regras que dependem do "hoje"
public sealed class RelogioFixo(DateTimeOffset agora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => agora;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public static class BancoEmMemoria
{
    public const string UsuarioPadrao = "usuario-teste";

    // Contexto de um banco em memória, com o usuário informado. Use o mesmo nomeBanco para
    // abrir o mesmo banco com outro usuário (testes de isolamento).
    public static AppDbContext Criar(string? usuarioId = UsuarioPadrao, string? nomeBanco = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(nomeBanco ?? Guid.NewGuid().ToString())
            .Options;
        var ctx = new AppDbContext(options, new UsuarioFixo(usuarioId));
        ctx.Database.EnsureCreated();
        return ctx;
    }

    // Configuração (renda 0, alerta 90%) e as 10 categorias padrão (Moradia = 1 ... Outros = 10)
    public static void CriarDadosIniciais(AppDbContext ctx) =>
        new DadosIniciaisService(new ConfiguracaoRepository(ctx), new CategoriaRepository(ctx), ctx)
            .GarantirAsync(TestContext.Current.CancellationToken).GetAwaiter().GetResult();
}
