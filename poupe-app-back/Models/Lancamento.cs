using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PoupeApp.Models;

// Cada linha das abas mensais (Descrição | Categoria | Parcela | Valor | Status)
[Table("Lancamentos")]
public class Lancamento
{
    [Key]
    public int LancamentoId { get; set; }

    [Required]
    [StringLength(150)]
    public string Descricao { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Valor { get; set; }

    // Usado só em Set/Out/2026, quando a planilha tinha 2 colunas de valores ("Valor alt.")
    [Column(TypeName = "decimal(18,2)")]
    public decimal? ValorAlternativo { get; set; }

    public StatusLancamento Status { get; set; } = StatusLancamento.Pendente;

    // ----- Relacionamentos -----
    public int MesReferenciaId { get; set; }
    public MesReferencia? MesReferencia { get; set; }

    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    // Opcional: preenchido quando o lançamento é uma parcela (campo "Parcela (opcional)" do app, ex.: 3/10)
    public int? ParcelamentoId { get; set; }
    public Parcelamento? Parcelamento { get; set; }

    // Número da parcela neste lançamento (o "3" de 3/10). O total vem de Parcelamento.NumeroParcelas
    public int? NumeroParcela { get; set; }

    [NotMapped]
    public string? ParcelaTexto =>
        ParcelamentoId.HasValue && NumeroParcela.HasValue && Parcelamento != null
            ? $"{NumeroParcela}/{Parcelamento.NumeroParcelas}"
            : null;
}