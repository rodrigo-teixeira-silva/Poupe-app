using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Common.Interfaces;

public interface IMesReferenciaRepository : IRepository<MesReferencia>
{
    // Com os lançamentos carregados (necessários para os totais do mês)
    Task<IReadOnlyList<MesReferencia>> ListarAsync(int? ano = null, CancellationToken cancellationToken = default);
    Task<MesReferencia?> ObterComLancamentosAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExisteAsync(int ano, int mes, int? ignorarId = null, CancellationToken cancellationToken = default);
    // Rastreado (pode ser alterado); null se o mês não existir
    Task<MesReferencia?> ObterPorAnoMesAsync(int ano, int mes, CancellationToken cancellationToken = default);
    // Meses a partir de ano/mês (inclusive), rastreados para poderem ser alterados
    Task<IReadOnlyList<MesReferencia>> ListarAPartirDeAsync(int ano, int mes, CancellationToken cancellationToken = default);
}
