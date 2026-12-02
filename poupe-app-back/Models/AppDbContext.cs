using PoupeApp.Models;
using Microsoft.EntityFrameworkCore;

namespace PoupeApp.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Configuracao> Configuracoes => Set<Configuracao>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<MesReferencia> MesesReferencia => Set<MesReferencia>();
    public DbSet<Lancamento> Lancamentos => Set<Lancamento>();
    public DbSet<Parcelamento> Parcelamentos => Set<Parcelamento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Status salvo como texto ("Pago"/"Pendente") no banco
        modelBuilder.Entity<Lancamento>()
            .Property(l => l.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Um único registro por mês/ano
        modelBuilder.Entity<MesReferencia>()
            .HasIndex(m => new { m.Ano, m.Mes })
            .IsUnique();

        // Categoria não pode ser apagada se houver lançamentos usando ela
        modelBuilder.Entity<Lancamento>()
            .HasOne(l => l.Categoria)
            .WithMany(c => c.Lancamentos)
            .HasForeignKey(l => l.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Apagar o mês apaga os lançamentos dele
        modelBuilder.Entity<Lancamento>()
            .HasOne(l => l.MesReferencia)
            .WithMany(m => m.Lancamentos)
            .HasForeignKey(l => l.MesReferenciaId)
            .OnDelete(DeleteBehavior.Cascade);

        // Apagar o parcelamento mantém os lançamentos (só solta o vínculo)
        modelBuilder.Entity<Lancamento>()
            .HasOne(l => l.Parcelamento)
            .WithMany(p => p.Lancamentos)
            .HasForeignKey(l => l.ParcelamentoId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Categoria>()
            .HasIndex(c => c.Nome)
            .IsUnique();

        // Seeds iniciais (valores da aba Config)
        modelBuilder.Entity<Configuracao>().HasData(
            new Configuracao { ConfiguracaoId = 1, RendaMensalBase = 6000m, PercentualAlerta = 0.90m });

        modelBuilder.Entity<Categoria>().HasData(
            new Categoria { CategoriaId = 1, Nome = "Moradia" },
            new Categoria { CategoriaId = 2, Nome = "Contas" },
            new Categoria { CategoriaId = 3, Nome = "Alimentação" },
            new Categoria { CategoriaId = 4, Nome = "Saúde e bem-estar" },
            new Categoria { CategoriaId = 5, Nome = "Educação" },
            new Categoria { CategoriaId = 6, Nome = "Pessoal" },
            new Categoria { CategoriaId = 7, Nome = "Compras" },
            new Categoria { CategoriaId = 8, Nome = "Impostos" },
            new Categoria { CategoriaId = 9, Nome = "Parcelamentos" },
            new Categoria { CategoriaId = 10, Nome = "Outros" });
    }
}