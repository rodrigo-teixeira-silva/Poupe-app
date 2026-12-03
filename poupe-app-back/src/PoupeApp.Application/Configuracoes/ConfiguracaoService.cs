using PoupeApp.Application.Common;
using PoupeApp.Application.Common.Exceptions;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Configuracoes;

public class ConfiguracaoService(
    IConfiguracaoRepository repository,
    IMesReferenciaRepository meses,
    TimeProvider tempo,
    IUnitOfWork unitOfWork) : IConfiguracaoService
{
    public async Task<ConfiguracaoDto> ObterAsync(CancellationToken cancellationToken = default) =>
        ConfiguracaoDto.De(await ObterEntidadeAsync(cancellationToken));

    public async Task<ConfiguracaoDto> AtualizarAsync(AtualizarConfiguracaoRequest request, CancellationToken cancellationToken = default)
    {
        Validar.NaoNegativo(request.RendaMensalBase, "Renda mensal base");
        Validar.Intervalo(request.PercentualAlerta, 0.01m, 1m, "Percentual de alerta");

        var configuracao = await ObterEntidadeAsync(cancellationToken);
        var rendaAntiga = configuracao.RendaMensalBase;

        configuracao.RendaMensalBase = request.RendaMensalBase;
        configuracao.PercentualAlerta = request.PercentualAlerta;

        if (request.RendaMensalBase != rendaAntiga)
            await AplicarNovaRendaBaseAsync(rendaAntiga, request.RendaMensalBase, cancellationToken);

        // Configuração e meses são salvos juntos (uma transação)
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ConfiguracaoDto.De(configuracao);
    }

    // Regra da renda base: cada mês guarda a sua. Ao mudar a renda da configuração, o mês atual e os
    // próximos que ainda usam o valor antigo passam a usar o novo. Meses passados (histórico) e meses
    // com renda ajustada manualmente (valor diferente do antigo) não mudam.
    private async Task AplicarNovaRendaBaseAsync(decimal rendaAntiga, decimal rendaNova, CancellationToken cancellationToken)
    {
        var hoje = tempo.GetLocalNow();
        foreach (var mes in await meses.ListarAPartirDeAsync(hoje.Year, hoje.Month, cancellationToken))
        {
            if (mes.RendaBase == rendaAntiga)
                mes.RendaBase = rendaNova;
        }
    }

    private async Task<Configuracao> ObterEntidadeAsync(CancellationToken cancellationToken) =>
        await repository.ObterAsync(cancellationToken)
        ?? throw new NotFoundException("Configuração não encontrada. Aplique as migrations do banco.");
}
