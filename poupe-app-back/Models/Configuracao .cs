using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PoupeApp.Models;

// Aba "Config": renda base e % de alerta. Mantenha apenas 1 registro (Id = 1).
[Table("Configuracoes")]
public class Configuracao
{
    [Key]
    public int ConfiguracaoId { get; set; }

    // Renda mensal base (R$) - ex.: 6000
    [Column(TypeName = "decimal(18,2)")]
    public decimal RendaMensalBase { get; set; }

    // Alerta quando gastos passarem de X% da renda - ex.: 0.90 (90%)
    [Column(TypeName = "decimal(5,4)")]
    public decimal PercentualAlerta { get; set; } = 0.90m;
}
