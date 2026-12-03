using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Common.Exceptions;
using PoupeApp.Application.Configuracoes;
using PoupeApp.Domain.Entities;
using PoupeApp.Infra.Persistence;
using PoupeApp.Infra.Persistence.Repositories;
using PoupeApp.Tests.Apoio;

namespace PoupeApp.Tests.Application;

// Regra da renda base ao mudar a configuração, com o "hoje" fixo em 15/06/2026
public class ConfiguracaoServiceTests : IDisposable
{
    private readonly AppDbContext _ctx;
    private readonly ConfiguracaoService _service;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ConfiguracaoServiceTests()
    {
        _ctx = BancoEmMemoria.Criar();
        BancoEmMemoria.CriarDadosIniciais(_ctx);
        _ctx.Configuracoes.Single().RendaMensalBase = 6000m; // renda atual do usuário

        // 2026 inteiro com a renda 6000, exceto agosto, ajustado manualmente para 6500; e janeiro de 2027
        for (var mes = 1; mes <= 12; mes++)
            _ctx.MesesReferencia.Add(new MesReferencia { Ano = 2026, Mes = mes, RendaBase = mes == 8 ? 6500m : 6000m });
        _ctx.MesesReferencia.Add(new MesReferencia { Ano = 2027, Mes = 1, RendaBase = 6000m });
        _ctx.SaveChanges();

        var hoje = new RelogioFixo(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));
        _service = new ConfiguracaoService(new ConfiguracaoRepository(_ctx), new MesReferenciaRepository(_ctx), hoje, _ctx);
    }

    public void Dispose() => _ctx.Dispose();

    private decimal Renda(int ano, int mes) => _ctx.MesesReferencia.AsNoTracking().Single(m => m.Ano == ano && m.Mes == mes).RendaBase;

    [Fact]
    public async Task MudarRendaBase_AtualizaMesAtualEProximos()
    {
        await _service.AtualizarAsync(new AtualizarConfiguracaoRequest(7000m, 0.9m), Ct);

        Assert.Equal(7000m, Renda(2026, 6));  // mês atual
        Assert.Equal(7000m, Renda(2026, 12));
        Assert.Equal(7000m, Renda(2027, 1));  // ano seguinte
    }

    [Fact]
    public async Task MudarRendaBase_NaoMudaMesesPassadosNemAjustadosManualmente()
    {
        await _service.AtualizarAsync(new AtualizarConfiguracaoRequest(7000m, 0.9m), Ct);

        Assert.Equal(6000m, Renda(2026, 1));  // passado: histórico preservado
        Assert.Equal(6000m, Renda(2026, 5));
        Assert.Equal(6500m, Renda(2026, 8));  // futuro, mas com renda própria
    }

    [Fact]
    public async Task MudarSoOAlerta_NaoMexeNosMeses()
    {
        var dto = await _service.AtualizarAsync(new AtualizarConfiguracaoRequest(6000m, 0.8m), Ct);

        Assert.Equal(0.8m, dto.PercentualAlerta);
        Assert.Equal(6000m, Renda(2026, 7));
    }

    [Theory]
    [InlineData(-1, 0.9)]
    [InlineData(6000, 0)]
    [InlineData(6000, 1.5)]
    public async Task ValoresInvalidos_LancamValidation(decimal renda, decimal alerta)
    {
        await Assert.ThrowsAsync<ValidationException>(() => _service.AtualizarAsync(new AtualizarConfiguracaoRequest(renda, alerta), Ct));
    }
}
