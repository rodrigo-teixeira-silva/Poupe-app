using Microsoft.EntityFrameworkCore;
using PoupeApp.Domain.Entities;
using PoupeApp.Domain.Enums;
using PoupeApp.Infra.Persistence;

namespace PoupeApp.Tests.Infra;

public class AppDbContextTests
{
    private static AppDbContext CriarContexto()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var ctx = new AppDbContext(options);
        ctx.Database.EnsureCreated();
        return ctx;
    }

    [Fact]
    public void Seed_CriaConfiguracaoPadrao()
    {
        using var ctx = CriarContexto();

        var cfg = Assert.Single(ctx.Configuracoes);
        Assert.Equal(6000m, cfg.RendaMensalBase);
        Assert.Equal(0.90m, cfg.PercentualAlerta);
    }

    [Fact]
    public void Seed_CriaDezCategorias()
    {
        using var ctx = CriarContexto();

        Assert.Equal(10, ctx.Categorias.Count());
        Assert.Contains(ctx.Categorias, c => c.Nome == "Moradia");
        Assert.Contains(ctx.Categorias, c => c.Nome == "Outros");
    }

    [Fact]
    public void Status_EhSalvoComoTexto()
    {
        using var ctx = CriarContexto();
        var prop = ctx.Model.FindEntityType(typeof(Lancamento))!.FindProperty(nameof(Lancamento.Status))!;

        Assert.Equal(typeof(string), prop.GetTypeMapping().Converter!.ProviderClrType);
        Assert.Equal(20, prop.GetMaxLength());
    }

    [Fact]
    public void MesReferencia_TemIndiceUnicoPorAnoEMes()
    {
        using var ctx = CriarContexto();
        var entity = ctx.Model.FindEntityType(typeof(MesReferencia))!;

        var idx = Assert.Single(entity.GetIndexes(), i => i.IsUnique);
        Assert.Equal(new[] { "Ano", "Mes" }, idx.Properties.Select(p => p.Name));
    }

    [Theory]
    [InlineData(typeof(Categoria), DeleteBehavior.Restrict)]
    [InlineData(typeof(MesReferencia), DeleteBehavior.Cascade)]
    [InlineData(typeof(Parcelamento), DeleteBehavior.SetNull)]
    public void Lancamento_RegrasDeExclusaoDasRelacoes(Type principal, DeleteBehavior esperado)
    {
        using var ctx = CriarContexto();
        var fk = ctx.Model.FindEntityType(typeof(Lancamento))!
            .GetForeignKeys()
            .Single(f => f.PrincipalEntityType.ClrType == principal);

        Assert.Equal(esperado, fk.DeleteBehavior);
    }

    [Fact]
    public void Lancamento_PodeSerSalvoECarregadoComRelacoes()
    {
        using var ctx = CriarContexto();
        var mes = new MesReferencia { Ano = 2026, Mes = 12, RendaBase = 6000m };
        var parc = new Parcelamento { Descricao = "TV", ValorParcela = 200m, NumeroParcelas = 10, PrimeiraParcela = new DateTime(2026, 5, 1) };
        ctx.AddRange(mes, parc);
        ctx.Lancamentos.Add(new Lancamento
        {
            Descricao = "TV parcela", Valor = 200m, CategoriaId = 9,
            MesReferencia = mes, Parcelamento = parc, NumeroParcela = 8, Status = StatusLancamento.Pago
        });
        ctx.SaveChanges();
        ctx.ChangeTracker.Clear();

        var carregado = ctx.MesesReferencia
            .Include(m => m.Lancamentos!).ThenInclude(l => l.Parcelamento)
            .Single();

        var l = Assert.Single(carregado.Lancamentos!);
        Assert.Equal("8/10", l.ParcelaTexto);
        Assert.Equal(5800m, carregado.Positivo);
        Assert.Equal(0m, carregado.Pendente);
    }
}
