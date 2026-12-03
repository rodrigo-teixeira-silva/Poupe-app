using PoupeApp.Domain.Common;
using PoupeApp.Domain.Enums;

namespace PoupeApp.Domain.Entities;

// Cada aba mensal da planilha ("Janeiro 26", "Novembro 26"...) vira um registro aqui
public class MesReferencia : IPertenceAoUsuario
{
    public int MesReferenciaId { get; set; }

    // Dono do registro (preenchido automaticamente ao salvar)
    public string UsuarioId { get; set; } = string.Empty;

    // 2000..2100
    public int Ano { get; set; }

    // 1..12
    public int Mes { get; set; }

    // Renda base do mês (copiada de Configuracao ao criar o mês, para não alterar o histórico)
    public decimal RendaBase { get; set; }

    // Renda extra (Unip e outras)
    public decimal RendaExtra { get; set; }

    // "Valores a parte" (antigo "Caju"): fica fora do cálculo do POSITIVO
    public decimal ValoresAParte { get; set; }

    public ICollection<Lancamento>? Lancamentos { get; set; } = new HashSet<Lancamento>();

    // ----- Calculados (ignorados no banco). Carregue os Lancamentos com Include() -----
    public decimal TotalRenda => RendaBase + RendaExtra;

    public decimal TotalGastos => Lancamentos?.Sum(l => l.Valor) ?? 0m;

    public decimal Positivo => TotalRenda - TotalGastos;

    public decimal Pendente => Lancamentos?
        .Where(l => l.Status == StatusLancamento.Pendente)
        .Sum(l => l.Valor) ?? 0m;

    public decimal PercentualGasto => TotalRenda == 0 ? 0 : TotalGastos / TotalRenda;
}
