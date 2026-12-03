using PoupeApp.Application.Common.Paginacao;

namespace PoupeApp.Application.Lancamentos;

public interface ILancamentoService
{
    Task<Pagina<LancamentoDto>> ListarAsync(FiltroLancamentos filtro, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LancamentoDto>> ListarPorMesAsync(int mesReferenciaId, CancellationToken cancellationToken = default);
    Task<LancamentoDto> ObterPorIdAsync(int id, CancellationToken cancellationToken = default);
    Task<LancamentoDto> CriarAsync(SalvarLancamentoRequest request, CancellationToken cancellationToken = default);
    Task<LancamentoDto> AtualizarAsync(int id, SalvarLancamentoRequest request, CancellationToken cancellationToken = default);
    Task<LancamentoDto> AlterarStatusAsync(int id, AlterarStatusRequest request, CancellationToken cancellationToken = default);
    Task ExcluirAsync(int id, CancellationToken cancellationToken = default);
}
