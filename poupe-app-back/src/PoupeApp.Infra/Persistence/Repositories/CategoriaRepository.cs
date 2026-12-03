using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Infra.Persistence.Repositories;

public class CategoriaRepository(AppDbContext context) : Repository<Categoria>(context), ICategoriaRepository
{
    public async Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken cancellationToken = default) =>
        await Set.AsNoTracking().OrderBy(c => c.Nome).ToListAsync(cancellationToken);

    public Task<bool> ExisteComNomeAsync(string nome, int? ignorarId = null, CancellationToken cancellationToken = default) =>
        Set.AnyAsync(c => c.Nome.ToLower() == nome.ToLower() && (ignorarId == null || c.CategoriaId != ignorarId), cancellationToken);

    public Task<Categoria?> ObterPorNomeAsync(string nome, CancellationToken cancellationToken = default) =>
        Set.FirstOrDefaultAsync(c => c.Nome.ToLower() == nome.ToLower(), cancellationToken);

    public Task<bool> EmUsoAsync(int id, CancellationToken cancellationToken = default) =>
        Context.Lancamentos.AnyAsync(l => l.CategoriaId == id, cancellationToken);
}
