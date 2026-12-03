using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Common;
using PoupeApp.Domain.Entities;
using PoupeApp.Infra.Identity;

namespace PoupeApp.Infra.Persistence;

// Banco do app + tabelas do Identity (usuários). Isolamento por usuário:
// - consultas: filtro global em cada entidade (só os registros do usuário atual);
// - gravação: o UsuarioId dos registros novos é preenchido com o usuário atual.
public class AppDbContext(DbContextOptions<AppDbContext> options, IUsuarioAtual usuarioAtual)
    : IdentityDbContext<Usuario>(options), IUnitOfWork
{
    public DbSet<Configuracao> Configuracoes => Set<Configuracao>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<MesReferencia> MesesReferencia => Set<MesReferencia>();
    public DbSet<Lancamento> Lancamentos => Set<Lancamento>();
    public DbSet<Parcelamento> Parcelamentos => Set<Parcelamento>();

    // Usado nos filtros globais: o EF lê o valor a cada consulta, desta instância do contexto.
    // Sem usuário autenticado (null), nenhum registro é visível.
    private string? UsuarioAtualId => usuarioAtual.Id;

    // IUnitOfWork.SaveChangesAsync (e também o SaveChanges síncrono) passam por estas sobrecargas.
    // Ambas preenchem o dono dos registros novos e traduzem erros do banco em exceções da Application.
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PreencherUsuario();
        try
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch (DbUpdateException ex) when (ErrosDoBanco.Traduzir(ex) is { } traduzida)
        {
            throw traduzida;
        }
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        PreencherUsuario();
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateException ex) when (ErrosDoBanco.Traduzir(ex) is { } traduzida)
        {
            throw traduzida;
        }
    }

    private void PreencherUsuario()
    {
        foreach (var entry in ChangeTracker.Entries<IPertenceAoUsuario>())
        {
            if (entry.State == EntityState.Added && string.IsNullOrEmpty(entry.Entity.UsuarioId))
                entry.Entity.UsuarioId = UsuarioAtualId
                    ?? throw new InvalidOperationException("Não há usuário autenticado para gravar os dados.");
            else if (entry.State == EntityState.Modified)
                entry.Property(e => e.UsuarioId).IsModified = false; // o dono de um registro nunca muda
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // tabelas do Identity

        // Aplica todas as classes IEntityTypeConfiguration<T> da pasta Configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Filtro global: cada usuário só enxerga os próprios registros
        modelBuilder.Entity<Configuracao>().HasQueryFilter(e => e.UsuarioId == UsuarioAtualId);
        modelBuilder.Entity<Categoria>().HasQueryFilter(e => e.UsuarioId == UsuarioAtualId);
        modelBuilder.Entity<MesReferencia>().HasQueryFilter(e => e.UsuarioId == UsuarioAtualId);
        modelBuilder.Entity<Lancamento>().HasQueryFilter(e => e.UsuarioId == UsuarioAtualId);
        modelBuilder.Entity<Parcelamento>().HasQueryFilter(e => e.UsuarioId == UsuarioAtualId);
    }
}
