using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Parcelamentos;

// Datas como DateOnly ("2026-01-01" no JSON). Os campos calculados usam a data de "hoje" do TimeProvider
public record ParcelamentoDto(
    int Id,
    string Descricao,
    decimal ValorParcela,
    int NumeroParcelas,
    DateOnly PrimeiraParcela,
    DateOnly UltimaParcela,
    decimal ValorTotal,
    int ParcelasLancadas,
    int ParcelasRestantes,
    decimal SaldoRestante,
    bool Quitado)
{
    public static ParcelamentoDto De(Parcelamento p, DateTime hoje) => new(
        p.ParcelamentoId,
        p.Descricao,
        p.ValorParcela,
        p.NumeroParcelas,
        DateOnly.FromDateTime(p.PrimeiraParcela),
        DateOnly.FromDateTime(p.UltimaParcela),
        p.ValorTotal,
        p.ParcelasLancadasEm(hoje),
        p.ParcelasRestantesEm(hoje),
        p.SaldoRestanteEm(hoje),
        p.QuitadoEm(hoje));
}

// Usado para criar (POST) e para atualizar (PUT). PrimeiraParcela: o dia é ignorado (vira dia 1)
public record SalvarParcelamentoRequest(string Descricao, decimal ValorParcela, int NumeroParcelas, DateOnly PrimeiraParcela);

// CategoriaId opcional: sem ele, usa a categoria "Parcelamentos" do usuário
public record GerarLancamentosRequest(int? CategoriaId = null);

// Quantos lançamentos foram criados, quantas parcelas já tinham lançamento e quantos meses foram criados
public record GerarLancamentosResultado(int LancamentosCriados, int ParcelasQueJaExistiam, int MesesCriados);
