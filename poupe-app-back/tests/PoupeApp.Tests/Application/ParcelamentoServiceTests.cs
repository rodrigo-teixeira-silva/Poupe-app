using PoupeApp.Application.Parcelamentos;
using PoupeApp.Domain.Entities;
using PoupeApp.Infra.Persistence;
using PoupeApp.Infra.Persistence.Repositories;
using PoupeApp.Tests.Apoio;

namespace PoupeApp.Tests.Application;

// As parcelas lançadas/restantes usam o "hoje" do TimeProvider (aqui fixo em 15/06/2026)
public class ParcelamentoServiceTests : IDisposable
{
    private readonly AppDbContext _ctx = BancoEmMemoria.Criar();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ParcelamentoService Service(DateTimeOffset hoje) => new(
        new ParcelamentoRepository(_ctx), new LancamentoRepository(_ctx), new MesReferenciaRepository(_ctx),
        new CategoriaRepository(_ctx), new ConfiguracaoRepository(_ctx), new RelogioFixo(hoje), _ctx);

    public void Dispose() => _ctx.Dispose();

    [Theory]
    [InlineData(2026, 6, 6, 4, 400, false)]   // jun/26: 6 de 10 lançadas
    [InlineData(2025, 12, 0, 10, 1000, false)] // antes da primeira parcela
    [InlineData(2027, 1, 10, 0, 0, true)]      // depois da última: quitado
    public async Task CalculosUsamODiaDoTimeProvider(int ano, int mes, int lancadas, int restantes, decimal saldo, bool quitado)
    {
        _ctx.Parcelamentos.Add(new Parcelamento { Descricao = "TV", ValorParcela = 100m, NumeroParcelas = 10, PrimeiraParcela = new DateTime(2026, 1, 1) });
        await _ctx.SaveChangesAsync(Ct);

        var dto = Assert.Single(await Service(new DateTimeOffset(ano, mes, 15, 12, 0, 0, TimeSpan.Zero)).ListarAsync(Ct));

        Assert.Equal((lancadas, restantes, saldo, quitado), (dto.ParcelasLancadas, dto.ParcelasRestantes, dto.SaldoRestante, dto.Quitado));
    }
}
