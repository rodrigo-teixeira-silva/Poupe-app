namespace PoupeApp.Application.Common.Interfaces;

// Confirma (commit) as alterações feitas pelos repositórios. Implementado pelo AppDbContext na Infra.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
