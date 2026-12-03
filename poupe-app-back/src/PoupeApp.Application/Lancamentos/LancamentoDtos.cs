using PoupeApp.Domain.Entities;
using PoupeApp.Domain.Enums;

namespace PoupeApp.Application.Lancamentos;

public record LancamentoDto(
    int Id,
    string Descricao,
    decimal Valor,
    decimal? ValorAlternativo,
    string Status,
    int MesReferenciaId,
    int Ano,
    int Mes,
    int CategoriaId,
    string? Categoria,
    int? ParcelamentoId,
    int? NumeroParcela,
    string? Parcela)
{
    // Espera o lançamento com MesReferencia, Categoria e Parcelamento carregados
    public static LancamentoDto De(Lancamento l) => new(
        l.LancamentoId,
        l.Descricao,
        l.Valor,
        l.ValorAlternativo,
        l.Status.ToString(),
        l.MesReferenciaId,
        l.MesReferencia?.Ano ?? 0,
        l.MesReferencia?.Mes ?? 0,
        l.CategoriaId,
        l.Categoria?.Nome,
        l.ParcelamentoId,
        l.NumeroParcela,
        l.ParcelaTexto);
}

// Usado para criar (POST) e para atualizar (PUT). Status em texto: "Pago" ou "Pendente" (padrão)
public record SalvarLancamentoRequest(
    string Descricao,
    decimal Valor,
    decimal? ValorAlternativo,
    StatusLancamento Status,
    int MesReferenciaId,
    int CategoriaId,
    int? ParcelamentoId,
    int? NumeroParcela);

public record AlterarStatusRequest(StatusLancamento Status);

// Filtros da listagem (todos opcionais). Sem Pagina, devolve todos os itens que atendem ao filtro
public record FiltroLancamentos(
    int? Ano = null,
    int? CategoriaId = null,
    StatusLancamento? Status = null,
    int? Pagina = null,
    int? TamanhoPagina = null)
{
    public const int TamanhoPaginaPadrao = 50;
    public const int TamanhoPaginaMaximo = 500;
}
