using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Infra.Persistence.Repositories;

public class CategoriaRepository(AppDbContext context) : ICategoriaRepository
{
    public async Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken cancellationToken = default) =>
        await context.Categorias.AsNoTracking().OrderBy(c => c.Nome).ToListAsync(cancellationToken);

    public Task<Categoria?> ObterPorIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.Categorias.AsNoTracking().FirstOrDefaultAsync(c => c.CategoriaId == id, cancellationToken);

    public Task<bool> ExisteComNomeAsync(string nome, CancellationToken cancellationToken = default) =>
        context.Categorias.AnyAsync(c => c.Nome.ToLower() == nome.ToLower(), cancellationToken);

    public void Adicionar(Categoria categoria) => context.Categorias.Add(categoria);
}
