using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Meses;

// Os totais são calculados pela entidade (ela precisa vir com os lançamentos carregados)
public record MesReferenciaDto(
    int Id,
    int Ano,
    int Mes,
    decimal RendaBase,
    decimal RendaExtra,
    decimal ValoresAParte,
    decimal TotalRenda,
    decimal TotalGastos,
    decimal Positivo,
    decimal Pendente,
    decimal PercentualGasto,
    int QuantidadeLancamentos)
{
    public static MesReferenciaDto De(MesReferencia m) => new(
        m.MesReferenciaId, m.Ano, m.Mes,
        m.RendaBase, m.RendaExtra, m.ValoresAParte,
        m.TotalRenda, m.TotalGastos, m.Positivo, m.Pendente, m.PercentualGasto,
        m.Lancamentos?.Count ?? 0);
}

// RendaBase opcional: se não vier, copia a renda base da Configuração (para não alterar o histórico depois)
public record CriarMesRequest(int Ano, int Mes, decimal? RendaBase, decimal RendaExtra, decimal ValoresAParte);

public record AtualizarMesRequest(decimal RendaBase, decimal RendaExtra, decimal ValoresAParte);
