using PoupeApp.Application.Common.Exceptions;

namespace PoupeApp.Application.Common;

// Validações de entrada usadas pelos serviços. Lançam ValidationException (HTTP 400).
public static class Validar
{
    // Texto obrigatório, sem espaços nas pontas e com tamanho máximo. Devolve o texto já "limpo"
    public static string Texto(string? valor, string campo, int tamanhoMaximo)
    {
        var texto = valor?.Trim() ?? string.Empty;
        if (texto.Length == 0)
            throw new ValidationException($"O campo {campo} é obrigatório.");
        if (texto.Length > tamanhoMaximo)
            throw new ValidationException($"O campo {campo} deve ter no máximo {tamanhoMaximo} caracteres.");
        return texto;
    }

    public static void NaoNegativo(decimal valor, string campo)
    {
        if (valor < 0)
            throw new ValidationException($"O campo {campo} não pode ser negativo.");
    }

    public static void Intervalo(int valor, int minimo, int maximo, string campo)
    {
        if (valor < minimo || valor > maximo)
            throw new ValidationException($"O campo {campo} deve estar entre {minimo} e {maximo}.");
    }

    public static void Intervalo(decimal valor, decimal minimo, decimal maximo, string campo)
    {
        if (valor < minimo || valor > maximo)
            throw new ValidationException($"O campo {campo} deve estar entre {minimo} e {maximo}.");
    }
}
