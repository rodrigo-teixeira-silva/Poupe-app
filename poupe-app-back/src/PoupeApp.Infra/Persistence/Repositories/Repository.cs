using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Common.Interfaces;

namespace PoupeApp.Infra.Persistence.Repositories;

// Base dos repositórios: operações comuns. Os repositórios específicos herdam desta classe
public abstract class Repository<T>(AppDbContext context) : IRepository<T> where T : class
{
    protected AppDbContext Context { get; } = context;
    protected DbSet<T> Set => Context.Set<T>();

    // Nome da chave primária (CategoriaId, LancamentoId...), lido do modelo do EF
    private string Chave => Context.Model.FindEntityType(typeof(T))!.FindPrimaryKey()!.Properties[0].Name;

    // Busca pela chave com uma consulta normal (que sempre aplica o filtro por usuário).
    // Devolve a entidade rastreada, pronta para alterar e salvar.
    public virtual Task<T?> ObterPorIdAsync(int id, CancellationToken cancellationToken = default) =>
        Set.FirstOrDefaultAsync(e => EF.Property<int>(e, Chave) == id, cancellationToken);

    public virtual Task<bool> ExisteAsync(int id, CancellationToken cancellationToken = default) =>
        Set.AnyAsync(e => EF.Property<int>(e, Chave) == id, cancellationToken);

    public void Adicionar(T entidade) => Set.Add(entidade);

    public void Remover(T entidade) => Set.Remove(entidade);
}
