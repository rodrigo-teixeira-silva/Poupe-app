namespace PoupeApp.Domain.Entities;

// Aba "Parcelas": compras parceladas (TV, Viagem, Bifê, Teclado, Nubank...)
public class Parcelamento
{
    public int ParcelamentoId { get; set; }

    public string Descricao { get; set; } = string.Empty;

    public decimal ValorParcela { get; set; }

    // 1..600
    public int NumeroParcelas { get; set; }

    // Mês da 1ª parcela (use sempre o dia 1)
    public DateTime PrimeiraParcela { get; set; }

    public ICollection<Lancamento>? Lancamentos { get; set; } = new HashSet<Lancamento>();

    // ----- Calculados (ignorados no banco) -----
    public decimal ValorTotal => ValorParcela * NumeroParcelas;

    public DateTime UltimaParcela => PrimeiraParcela.AddMonths(NumeroParcelas - 1);

    public int ParcelasLancadas => ParcelasLancadasEm(DateTime.Today);

    public int ParcelasRestantes => NumeroParcelas - ParcelasLancadas;

    public decimal SaldoRestante => ParcelasRestantes * ValorParcela;

    public bool Quitado => ParcelasRestantes == 0;

    // Quantas parcelas já caíram até a data informada (útil para relatórios e testes)
    public int ParcelasLancadasEm(DateTime data)
    {
        var n = (data.Year - PrimeiraParcela.Year) * 12 + data.Month - PrimeiraParcela.Month + 1;
        return Math.Max(0, Math.Min(NumeroParcelas, n));
    }
}
