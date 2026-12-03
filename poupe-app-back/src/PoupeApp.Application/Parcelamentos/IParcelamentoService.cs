namespace PoupeApp.Application.Parcelamentos;

public interface IParcelamentoService
{
    Task<IReadOnlyList<ParcelamentoDto>> ListarAsync(CancellationToken cancellationToken = default);
    Task<ParcelamentoDto> ObterPorIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ParcelamentoDto> CriarAsync(SalvarParcelamentoRequest request, CancellationToken cancellationToken = default);
    Task<ParcelamentoDto> AtualizarAsync(int id, SalvarParcelamentoRequest request, CancellationToken cancellationToken = default);
    // Exclui o parcelamento; os lançamentos ligados a ele ficam, só perdem o vínculo
    Task ExcluirAsync(int id, CancellationToken cancellationToken = default);

    // Cria um lançamento (Pendente) para cada parcela, no mês em que ela cai; cria os meses que faltarem.
    // Parcelas que já têm lançamento são puladas: rodar de novo não duplica nada.
    Task<GerarLancamentosResultado> GerarLancamentosAsync(int id, GerarLancamentosRequest request, CancellationToken cancellationToken = default);
}
