namespace PoupeApp.Domain.Entities;

// Aba "Config": renda base e % de alerta. Mantenha apenas 1 registro (Id = 1).
public class Configuracao
{
    public int ConfiguracaoId { get; set; }

    // Renda mensal base (R$) - ex.: 6000
    public decimal RendaMensalBase { get; set; }

    // Alerta quando gastos passarem de X% da renda - ex.: 0.90 (90%)
    public decimal PercentualAlerta { get; set; } = 0.90m;
}
