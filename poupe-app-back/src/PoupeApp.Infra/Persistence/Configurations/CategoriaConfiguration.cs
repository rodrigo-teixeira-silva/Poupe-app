using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Infra.Persistence.Configurations;

public class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> builder)
    {
        builder.ToTable("Categorias");
        builder.HasKey(c => c.CategoriaId);

        builder.Property(c => c.Nome).IsRequired().HasMaxLength(100);
        builder.HasIndex(c => c.Nome).IsUnique();

        // Seeds iniciais
        builder.HasData(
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
