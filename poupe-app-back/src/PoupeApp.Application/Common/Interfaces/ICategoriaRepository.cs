using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Common.Interfaces;

public interface ICategoriaRepository
{
    Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Categoria?> ObterPorIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExisteComNomeAsync(string nome, CancellationToken cancellationToken = default);
    void Adicionar(Categoria categoria);
}
