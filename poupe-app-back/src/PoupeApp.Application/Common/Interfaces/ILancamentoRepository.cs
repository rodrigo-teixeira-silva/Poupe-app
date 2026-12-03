using PoupeApp.Application.Common.Paginacao;
using PoupeApp.Application.Lancamentos;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Common.Interfaces;

public interface ILancamentoRepository : IRepository<Lancamento>
{
    // Com MesReferencia, Categoria e Parcelamento carregados (usados no DTO)
    Task<IReadOnlyList<Lancamento>> ListarPorMesAsync(int mesReferenciaId, CancellationToken cancellationToken = default);
    Task<Pagina<Lancamento>> ListarAsync(FiltroLancamentos filtro, CancellationToken cancellationToken = default);
    Task<Lancamento?> ObterCompletoAsync(int id, CancellationToken cancellationToken = default);

    // Já existe lançamento desta parcela deste parcelamento? (ignorarId: o próprio lançamento, na edição)
    Task<bool> ExisteParcelaAsync(int parcelamentoId, int numeroParcela, int? ignorarId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<int>> NumerosDeParcelaAsync(int parcelamentoId, CancellationToken cancellationToken = default);
}
