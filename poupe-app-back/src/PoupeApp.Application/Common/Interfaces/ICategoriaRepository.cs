using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Common.Interfaces;

public interface ICategoriaRepository : IRepository<Categoria>
{
    Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken cancellationToken = default);
    // ignorarId: na atualização, não compara a categoria com ela mesma
    Task<bool> ExisteComNomeAsync(string nome, int? ignorarId = null, CancellationToken cancellationToken = default);
    // Tem lançamentos usando a categoria? (ela não pode ser excluída)
    Task<bool> EmUsoAsync(int id, CancellationToken cancellationToken = default);
    Task<Categoria?> ObterPorNomeAsync(string nome, CancellationToken cancellationToken = default);
}
