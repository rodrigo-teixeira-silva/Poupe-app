namespace PoupeApp.Application.Configuracoes;

public interface IConfiguracaoService
{
    Task<ConfiguracaoDto> ObterAsync(CancellationToken cancellationToken = default);
    // Mudar a renda base atualiza o mês atual e os próximos que ainda usavam o valor antigo;
    // meses passados e meses com renda ajustada manualmente não mudam
    Task<ConfiguracaoDto> AtualizarAsync(AtualizarConfiguracaoRequest request, CancellationToken cancellationToken = default);
}
