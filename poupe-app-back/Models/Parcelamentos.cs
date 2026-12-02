using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PoupeApp.Models;

// Aba "Parcelas": compras parceladas (TV, Viagem, Bifê, Teclado, Nubank...)
[Table("Parcelamentos")]
public class Parcelamento
{
    public Parcelamento()
    {
        Lancamentos = new HashSet<Lancamento>();
    }

    [Key]
    public int ParcelamentoId { get; set; }

    [Required]
    [StringLength(150)]
    public string Descricao { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal ValorParcela { get; set; }

    [Range(1, 600)]
    public int NumeroParcelas { get; set; }

    // Mês da 1ª parcela (use sempre o dia 1)
    public DateTime PrimeiraParcela { get; set; }

    public ICollection<Lancamento>? Lancamentos { get; set; }

    // ----- Calculados (não vão para o banco) -----
    [NotMapped]
    public decimal ValorTotal => ValorParcela * NumeroParcelas;

    [NotMapped]
    public DateTime UltimaParcela => PrimeiraParcela.AddMonths(NumeroParcelas - 1);

    [NotMapped]
    public int ParcelasLancadas
    {
        get
        {
            var hoje = DateTime.Today;
            var n = (hoje.Year - PrimeiraParcela.Year) * 12 + hoje.Month - PrimeiraParcela.Month + 1;
            return Math.Max(0, Math.Min(NumeroParcelas, n));
        }
    }

    [NotMapped]
    public int ParcelasRestantes => NumeroParcelas - ParcelasLancadas;

    [NotMapped]
    public decimal SaldoRestante => ParcelasRestantes * ValorParcela;

    [NotMapped]
    public bool Quitado => ParcelasRestantes == 0;
}
