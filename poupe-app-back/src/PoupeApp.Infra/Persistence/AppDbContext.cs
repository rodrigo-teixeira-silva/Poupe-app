using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Infra.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Configuracao> Configuracoes => Set<Configuracao>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<MesReferencia> MesesReferencia => Set<MesReferencia>();
    public DbSet<Lancamento> Lancamentos => Set<Lancamento>();
    public DbSet<Parcelamento> Parcelamentos => Set<Parcelamento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplica todas as classes IEntityTypeConfiguration<T> da pasta Configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
