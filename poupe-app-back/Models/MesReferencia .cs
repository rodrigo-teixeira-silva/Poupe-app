using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
 
namespace PoupeApp.Models;
 
// Cada aba mensal da planilha ("Janeiro 26", "Novembro 26"...) vira um registro aqui
[Table("MesesReferencia")]
public class MesReferencia
{
    public MesReferencia()
    {
        Lancamentos = new HashSet<Lancamento>();
    }
 
    [Key]
    public int MesReferenciaId { get; set; }
 
    [Range(2000, 2100)]
    public int Ano { get; set; }
 
    [Range(1, 12)]
    public int Mes { get; set; }
 
    // Renda base do mês (copiada de Configuracao ao criar o mês, para não alterar o histórico)
    [Column(TypeName = "decimal(18,2)")]
    public decimal RendaBase { get; set; }
 
    // Renda extra (Unip e outras)
    [Column(TypeName = "decimal(18,2)")]
    public decimal RendaExtra { get; set; }
 
    // "Valores a parte" (antigo "Caju"): fica fora do cálculo do POSITIVO
    [Column(TypeName = "decimal(18,2)")]
    public decimal ValoresAParte { get; set; }
 
    public ICollection<Lancamento>? Lancamentos { get; set; }
 
    // ----- Calculados (não vão para o banco). Carregue os Lancamentos com Include() -----
    [NotMapped]
    public decimal TotalRenda => RendaBase + RendaExtra;
 
    [NotMapped]
    public decimal TotalGastos => Lancamentos?.Sum(l => l.Valor) ?? 0m;
 
    [NotMapped]
    public decimal Positivo => TotalRenda - TotalGastos;
 
    [NotMapped]
    public decimal Pendente => Lancamentos?
        .Where(l => l.Status == StatusLancamento.Pendente)
        .Sum(l => l.Valor) ?? 0m;
 
    [NotMapped]
    public decimal PercentualGasto => TotalRenda == 0 ? 0 : TotalGastos / TotalRenda;
}
 
