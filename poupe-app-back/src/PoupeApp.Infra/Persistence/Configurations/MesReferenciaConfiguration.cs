using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PoupeApp.Domain.Entities;
using PoupeApp.Infra.Identity;

namespace PoupeApp.Infra.Persistence.Configurations;

public class MesReferenciaConfiguration : IEntityTypeConfiguration<MesReferencia>
{
    public void Configure(EntityTypeBuilder<MesReferencia> builder)
    {
        builder.ToTable("MesesReferencia", t =>
        {
            t.HasCheckConstraint("CK_MesesReferencia_Ano", "\"Ano\" BETWEEN 2000 AND 2100");
            t.HasCheckConstraint("CK_MesesReferencia_Mes", "\"Mes\" BETWEEN 1 AND 12");
        });
        builder.HasKey(m => m.MesReferenciaId);

        builder.Property(m => m.RendaBase).HasPrecision(18, 2);
        builder.Property(m => m.RendaExtra).HasPrecision(18, 2);
        builder.Property(m => m.ValoresAParte).HasPrecision(18, 2);

        // Um único registro por mês/ano de cada usuário
        builder.HasIndex(m => new { m.UsuarioId, m.Ano, m.Mes }).IsUnique();

        // Dono do registro: excluir o usuário exclui os dados dele
        builder.Property(m => m.UsuarioId).IsRequired().HasMaxLength(450);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(m => m.UsuarioId).OnDelete(DeleteBehavior.Cascade);

        // Propriedades calculadas: não vão para o banco
        builder.Ignore(m => m.TotalRenda);
        builder.Ignore(m => m.TotalGastos);
        builder.Ignore(m => m.Positivo);
        builder.Ignore(m => m.Pendente);
        builder.Ignore(m => m.PercentualGasto);
    }
}
