using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Infra.Persistence.Configurations;

public class LancamentoConfiguration : IEntityTypeConfiguration<Lancamento>
{
    public void Configure(EntityTypeBuilder<Lancamento> builder)
    {
        builder.ToTable("Lancamentos");
        builder.HasKey(l => l.LancamentoId);

        builder.Property(l => l.Descricao).IsRequired().HasMaxLength(150);
        builder.Property(l => l.Valor).HasPrecision(18, 2);
        builder.Property(l => l.ValorAlternativo).HasPrecision(18, 2);

        // Status salvo como texto ("Pago"/"Pendente") no banco
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);

        builder.Ignore(l => l.ParcelaTexto);

        // Categoria não pode ser apagada se houver lançamentos usando ela
        builder.HasOne(l => l.Categoria)
            .WithMany(c => c.Lancamentos)
            .HasForeignKey(l => l.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Apagar o mês apaga os lançamentos dele
        builder.HasOne(l => l.MesReferencia)
            .WithMany(m => m.Lancamentos)
            .HasForeignKey(l => l.MesReferenciaId)
            .OnDelete(DeleteBehavior.Cascade);

        // Apagar o parcelamento mantém os lançamentos (só solta o vínculo)
        builder.HasOne(l => l.Parcelamento)
            .WithMany(p => p.Lancamentos)
            .HasForeignKey(l => l.ParcelamentoId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
