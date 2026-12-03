using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PoupeApp.Domain.Entities;
using PoupeApp.Infra.Identity;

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

        // Dono do registro: excluir o usuário exclui os dados dele
        builder.Property(l => l.UsuarioId).IsRequired().HasMaxLength(450);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(l => l.UsuarioId).OnDelete(DeleteBehavior.Cascade);

        // Categoria não pode ser apagada se houver lançamentos usando ela.
        // NoAction (e não Restrict): o PostgreSQL confere no fim do comando, o que permite
        // excluir um usuário (cascata em categorias e lançamentos ao mesmo tempo).
        builder.HasOne(l => l.Categoria)
            .WithMany(c => c.Lancamentos)
            .HasForeignKey(l => l.CategoriaId)
            .OnDelete(DeleteBehavior.NoAction);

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

        // Busca rápida das parcelas de um parcelamento (validação de parcela repetida)
        builder.HasIndex(l => new { l.ParcelamentoId, l.NumeroParcela });
    }
}
