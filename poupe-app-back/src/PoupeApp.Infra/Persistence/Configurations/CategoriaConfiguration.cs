using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PoupeApp.Domain.Entities;
using PoupeApp.Infra.Identity;

namespace PoupeApp.Infra.Persistence.Configurations;

public class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> builder)
    {
        builder.ToTable("Categorias");
        builder.HasKey(c => c.CategoriaId);

        builder.Property(c => c.Nome).IsRequired().HasMaxLength(100);
        // Nome único por usuário (cada usuário tem as próprias categorias)
        builder.HasIndex(c => new { c.UsuarioId, c.Nome }).IsUnique();

        // Dono do registro: excluir o usuário exclui os dados dele
        builder.Property(c => c.UsuarioId).IsRequired().HasMaxLength(450);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Cascade);
    }
}
