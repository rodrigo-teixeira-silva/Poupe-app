using PoupeApp.Domain.Entities;
using PoupeApp.Domain.Enums;

namespace PoupeApp.Tests.Domain;

public class MesReferenciaTests
{
    private static MesReferencia CriarMes(params (decimal valor, StatusLancamento status)[] lancamentos)
    {
        var mes = new MesReferencia { Ano = 2026, Mes = 11, RendaBase = 6000m, RendaExtra = 1000m };
        foreach (var (valor, status) in lancamentos)
            mes.Lancamentos!.Add(new Lancamento { Descricao = "x", Valor = valor, Status = status });
        return mes;
    }

    [Fact]
    public void TotalRenda_SomaRendaBaseEExtra()
    {
        Assert.Equal(7000m, CriarMes().TotalRenda);
    }

    [Fact]
    public void TotaisEPositivo_CalculadosAPartirDosLancamentos()
    {
        var mes = CriarMes((1500m, StatusLancamento.Pago), (500m, StatusLancamento.Pendente), (250m, StatusLancamento.Pendente));

        Assert.Equal(2250m, mes.TotalGastos);
        Assert.Equal(4750m, mes.Positivo);
        Assert.Equal(750m, mes.Pendente);
    }

    [Fact]
    public void ValoresAParte_NaoEntramNoPositivo()
    {
        var mes = CriarMes((1000m, StatusLancamento.Pago));
        mes.ValoresAParte = 800m;

        Assert.Equal(6000m, mes.Positivo);
    }

    [Fact]
    public void PercentualGasto_RendaZero_RetornaZero()
    {
        var mes = new MesReferencia();
        mes.Lancamentos!.Add(new Lancamento { Valor = 100m });

        Assert.Equal(0m, mes.PercentualGasto);
    }

    [Fact]
    public void PercentualGasto_DivideGastosPelaRenda()
    {
        var mes = CriarMes((3500m, StatusLancamento.Pago));

        Assert.Equal(0.5m, mes.PercentualGasto);
    }

    [Fact]
    public void SemLancamentosCarregados_TotaisSaoZero()
    {
        var mes = new MesReferencia { RendaBase = 100m, Lancamentos = null };

        Assert.Equal(0m, mes.TotalGastos);
        Assert.Equal(0m, mes.Pendente);
        Assert.Equal(100m, mes.Positivo);
    }
}

public class ParcelamentoTests
{
    private static DateTime PrimeiroDoMes(int mesesAPartirDeHoje)
    {
        var hoje = DateTime.Today;
        return new DateTime(hoje.Year, hoje.Month, 1).AddMonths(mesesAPartirDeHoje);
    }

    [Fact]
    public void ValorTotalEUltimaParcela()
    {
        var p = new Parcelamento { ValorParcela = 150m, NumeroParcelas = 10, PrimeiraParcela = new DateTime(2026, 3, 1) };

        Assert.Equal(1500m, p.ValorTotal);
        Assert.Equal(new DateTime(2026, 12, 1), p.UltimaParcela);
    }

    [Fact]
    public void ComecouHa2Meses_TemTresParcelasLancadas()
    {
        var p = new Parcelamento { ValorParcela = 100m, NumeroParcelas = 10, PrimeiraParcela = PrimeiroDoMes(-2) };

        Assert.Equal(3, p.ParcelasLancadasEm(DateTime.Today));
        Assert.Equal(7, p.ParcelasRestantesEm(DateTime.Today));
        Assert.Equal(700m, p.SaldoRestanteEm(DateTime.Today));
        Assert.False(p.QuitadoEm(DateTime.Today));
    }

    [Fact]
    public void ParcelamentoFuturo_NenhumaParcelaLancada()
    {
        var p = new Parcelamento { ValorParcela = 100m, NumeroParcelas = 5, PrimeiraParcela = PrimeiroDoMes(3) };

        Assert.Equal(0, p.ParcelasLancadasEm(DateTime.Today));
        Assert.Equal(500m, p.SaldoRestanteEm(DateTime.Today));
    }

    [Theory]
    [InlineData(1, 2026, 3)]
    [InlineData(3, 2026, 5)]
    [InlineData(10, 2026, 12)]
    public void MesDaParcela_ContaAPartirDaPrimeira(int numero, int ano, int mes)
    {
        var p = new Parcelamento { NumeroParcelas = 10, PrimeiraParcela = new DateTime(2026, 3, 1) };

        Assert.Equal(new DateTime(ano, mes, 1), p.MesDaParcela(numero));
    }

    [Theory]
    [InlineData(2026, 2, 0)]   // antes da 1ª parcela
    [InlineData(2026, 3, 1)]   // mês da 1ª parcela
    [InlineData(2026, 8, 6)]
    [InlineData(2027, 12, 10)] // depois da última: limitado ao total
    public void ParcelasLancadasEm_DataFixa(int ano, int mes, int esperado)
    {
        var p = new Parcelamento { ValorParcela = 100m, NumeroParcelas = 10, PrimeiraParcela = new DateTime(2026, 3, 1) };

        Assert.Equal(esperado, p.ParcelasLancadasEm(new DateTime(ano, mes, 15)));
    }

    [Fact]
    public void ParcelamentoAntigo_FicaQuitado()
    {
        var p = new Parcelamento { ValorParcela = 100m, NumeroParcelas = 6, PrimeiraParcela = PrimeiroDoMes(-24) };

        Assert.Equal(6, p.ParcelasLancadasEm(DateTime.Today));
        Assert.Equal(0m, p.SaldoRestanteEm(DateTime.Today));
        Assert.True(p.QuitadoEm(DateTime.Today));
    }
}

public class LancamentoTests
{
    [Fact]
    public void StatusPadrao_EhPendente()
    {
        Assert.Equal(StatusLancamento.Pendente, new Lancamento().Status);
    }

    [Fact]
    public void ParcelaTexto_ComParcelamento_FormataNumeroSobreTotal()
    {
        var l = new Lancamento
        {
            ParcelamentoId = 1,
            NumeroParcela = 3,
            Parcelamento = new Parcelamento { ParcelamentoId = 1, NumeroParcelas = 10 }
        };

        Assert.Equal("3/10", l.ParcelaTexto);
    }

    [Fact]
    public void ParcelaTexto_SemParcelamento_EhNulo()
    {
        Assert.Null(new Lancamento().ParcelaTexto);
    }
}
