namespace PoupeApp.Application.Common.Interfaces;

// Operações comuns a todos os repositórios. Implementado por Infra/Persistence/Repositories/Repository.cs
public interface IRepository<T> where T : class
{
    // Busca pela chave primária. A entidade volta rastreada: alterações nela são salvas no SaveChangesAsync
    Task<T?> ObterPorIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExisteAsync(int id, CancellationToken cancellationToken = default);
    void Adicionar(T entidade);
    void Remover(T entidade);
}
