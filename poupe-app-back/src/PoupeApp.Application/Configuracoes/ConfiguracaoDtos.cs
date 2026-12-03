using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Configuracoes;

public record ConfiguracaoDto(decimal RendaMensalBase, decimal PercentualAlerta)
{
    public static ConfiguracaoDto De(Configuracao c) => new(c.RendaMensalBase, c.PercentualAlerta);
}

// PercentualAlerta como fração: 0.9 = 90%
public record AtualizarConfiguracaoRequest(decimal RendaMensalBase, decimal PercentualAlerta);
