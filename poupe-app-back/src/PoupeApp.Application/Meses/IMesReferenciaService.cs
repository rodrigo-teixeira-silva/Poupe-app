namespace PoupeApp.Application.Meses;

public interface IMesReferenciaService
{
    Task<IReadOnlyList<MesReferenciaDto>> ListarAsync(int? ano = null, CancellationToken cancellationToken = default);
    Task<MesReferenciaDto> ObterPorIdAsync(int id, CancellationToken cancellationToken = default);
    Task<MesReferenciaDto> CriarAsync(CriarMesRequest request, CancellationToken cancellationToken = default);
    Task<MesReferenciaDto> AtualizarAsync(int id, AtualizarMesRequest request, CancellationToken cancellationToken = default);
    // Exclui o mês e, em cascata, os lançamentos dele
    Task ExcluirAsync(int id, CancellationToken cancellationToken = default);
}
