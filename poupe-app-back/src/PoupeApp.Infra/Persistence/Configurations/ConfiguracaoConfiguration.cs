using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Infra.Persistence.Configurations;

public class ConfiguracaoConfiguration : IEntityTypeConfiguration<Configuracao>
{
    public void Configure(EntityTypeBuilder<Configuracao> builder)
    {
        builder.ToTable("Configuracoes");
        builder.HasKey(c => c.ConfiguracaoId);

        builder.Property(c => c.RendaMensalBase).HasPrecision(18, 2);
        builder.Property(c => c.PercentualAlerta).HasPrecision(5, 4);

        // Seed inicial (valores da aba Config)
        builder.HasData(new Configuracao { ConfiguracaoId = 1, RendaMensalBase = 6000m, PercentualAlerta = 0.90m });
    }
}
