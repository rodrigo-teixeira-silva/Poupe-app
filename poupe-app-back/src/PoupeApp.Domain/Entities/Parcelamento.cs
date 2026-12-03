using PoupeApp.Domain.Common;

namespace PoupeApp.Domain.Entities;

// Aba "Parcelas": compras parceladas (TV, Viagem, Bifê, Teclado, Nubank...)
public class Parcelamento : IPertenceAoUsuario
{
    public int ParcelamentoId { get; set; }

    // Dono do registro (preenchido automaticamente ao salvar)
    public string UsuarioId { get; set; } = string.Empty;

    public string Descricao { get; set; } = string.Empty;

    public decimal ValorParcela { get; set; }

    // 1..600
    public int NumeroParcelas { get; set; }

    // Mês da 1ª parcela (use sempre o dia 1)
    public DateTime PrimeiraParcela { get; set; }

    public ICollection<Lancamento>? Lancamentos { get; set; } = new HashSet<Lancamento>();

    // ----- Calculados (não vão para o banco) -----
    public decimal ValorTotal => ValorParcela * NumeroParcelas;

    public DateTime UltimaParcela => PrimeiraParcela.AddMonths(NumeroParcelas - 1);

    // Os cálculos que dependem do "hoje" recebem a data (o serviço usa o TimeProvider),
    // para não dependerem do relógio da máquina e poderem ser testados com data fixa.

    // Quantas parcelas já caíram até a data informada
    public int ParcelasLancadasEm(DateTime data)
    {
        var n = (data.Year - PrimeiraParcela.Year) * 12 + data.Month - PrimeiraParcela.Month + 1;
        return Math.Max(0, Math.Min(NumeroParcelas, n));
    }

    public int ParcelasRestantesEm(DateTime data) => NumeroParcelas - ParcelasLancadasEm(data);

    public decimal SaldoRestanteEm(DateTime data) => ParcelasRestantesEm(data) * ValorParcela;

    public bool QuitadoEm(DateTime data) => ParcelasRestantesEm(data) == 0;

    // Mês (dia 1) em que cai a parcela de número informado (1 = primeira parcela)
    public DateTime MesDaParcela(int numero) => PrimeiraParcela.AddMonths(numero - 1);
}
