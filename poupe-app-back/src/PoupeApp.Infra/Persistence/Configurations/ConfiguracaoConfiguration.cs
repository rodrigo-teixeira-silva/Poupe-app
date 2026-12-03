using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PoupeApp.Domain.Entities;
using PoupeApp.Infra.Identity;

namespace PoupeApp.Infra.Persistence.Configurations;

public class ConfiguracaoConfiguration : IEntityTypeConfiguration<Configuracao>
{
    public void Configure(EntityTypeBuilder<Configuracao> builder)
    {
        builder.ToTable("Configuracoes");
        builder.HasKey(c => c.ConfiguracaoId);

        builder.Property(c => c.RendaMensalBase).HasPrecision(18, 2);
        builder.Property(c => c.PercentualAlerta).HasPrecision(5, 4);

        // Uma configuração por usuário (criada pelos dados iniciais, no primeiro acesso)
        builder.HasIndex(c => c.UsuarioId).IsUnique();

        // Dono do registro: excluir o usuário exclui os dados dele
        builder.Property(c => c.UsuarioId).IsRequired().HasMaxLength(450);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Cascade);
    }
}
