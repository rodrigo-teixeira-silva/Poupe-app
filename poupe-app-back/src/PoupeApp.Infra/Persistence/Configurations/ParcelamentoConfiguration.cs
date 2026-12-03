using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PoupeApp.Domain.Entities;
using PoupeApp.Infra.Identity;

namespace PoupeApp.Infra.Persistence.Configurations;

public class ParcelamentoConfiguration : IEntityTypeConfiguration<Parcelamento>
{
    public void Configure(EntityTypeBuilder<Parcelamento> builder)
    {
        builder.ToTable("Parcelamentos", t =>
            t.HasCheckConstraint("CK_Parcelamentos_NumeroParcelas", "\"NumeroParcelas\" BETWEEN 1 AND 600"));
        builder.HasKey(p => p.ParcelamentoId);

        builder.Property(p => p.Descricao).IsRequired().HasMaxLength(150);
        builder.Property(p => p.ValorParcela).HasPrecision(18, 2);

        // Só a data (mês da 1ª parcela), sem horário/fuso
        builder.Property(p => p.PrimeiraParcela).HasColumnType("date");

        // Propriedades calculadas: não vão para o banco (as que dependem da data são métodos)
        builder.Ignore(p => p.ValorTotal);
        builder.Ignore(p => p.UltimaParcela);

        // Dono do registro: excluir o usuário exclui os dados dele
        builder.Property(p => p.UsuarioId).IsRequired().HasMaxLength(450);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(p => p.UsuarioId).OnDelete(DeleteBehavior.Cascade);
    }
}
