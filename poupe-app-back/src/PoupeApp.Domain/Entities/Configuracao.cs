using PoupeApp.Domain.Common;

namespace PoupeApp.Domain.Entities;

// Aba "Config": renda base e % de alerta. Mantenha apenas 1 registro (Id = 1).
public class Configuracao : IPertenceAoUsuario
{
    public int ConfiguracaoId { get; set; }

    // Dono do registro (preenchido automaticamente ao salvar)
    public string UsuarioId { get; set; } = string.Empty;

    // Renda mensal base (R$) - ex.: 6000
    public decimal RendaMensalBase { get; set; }

    // Alerta quando gastos passarem de X% da renda - ex.: 0.90 (90%)
    public decimal PercentualAlerta { get; set; } = 0.90m;
}
