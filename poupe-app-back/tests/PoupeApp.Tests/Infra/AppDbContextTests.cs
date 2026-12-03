using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Usuarios;
using PoupeApp.Domain.Entities;
using PoupeApp.Domain.Enums;
using PoupeApp.Tests.Apoio;

namespace PoupeApp.Tests.Infra;

public class AppDbContextTests
{
    [Fact]
    public void DadosIniciais_CriamConfiguracaoECategoriasDoUsuario()
    {
        using var ctx = BancoEmMemoria.Criar();
        BancoEmMemoria.CriarDadosIniciais(ctx);

        var cfg = Assert.Single(ctx.Configuracoes);
        Assert.Equal(0m, cfg.RendaMensalBase);
        Assert.Equal(0.90m, cfg.PercentualAlerta);
        Assert.Equal(DadosIniciaisService.CategoriasPadrao, ctx.Categorias.OrderBy(c => c.CategoriaId).Select(c => c.Nome));
        Assert.All(ctx.Categorias, c => Assert.Equal(BancoEmMemoria.UsuarioPadrao, c.UsuarioId));
    }

    [Fact]
    public void DadosIniciais_RodarDeNovo_NaoDuplica()
    {
        using var ctx = BancoEmMemoria.Criar();
        BancoEmMemoria.CriarDadosIniciais(ctx);
        BancoEmMemoria.CriarDadosIniciais(ctx);

        Assert.Single(ctx.Configuracoes);
        Assert.Equal(10, ctx.Categorias.Count());
    }

    [Fact]
    public void AoSalvar_PreencheODonoComOUsuarioAtual()
    {
        using var ctx = BancoEmMemoria.Criar("ana");
        ctx.Categorias.Add(new Categoria { Nome = "Lazer" });
        ctx.SaveChanges();

        Assert.Equal("ana", ctx.Categorias.Single().UsuarioId);
    }

    [Fact]
    public void SemUsuarioAutenticado_NaoGrava()
    {
        using var ctx = BancoEmMemoria.Criar(usuarioId: null);
        ctx.Categorias.Add(new Categoria { Nome = "Lazer" });

        Assert.Throws<InvalidOperationException>(() => ctx.SaveChanges());
    }

    [Fact]
    public void CadaUsuarioSoEnxergaOsProprioDados()
    {
        var banco = Guid.NewGuid().ToString();
        using (var ana = BancoEmMemoria.Criar("ana", banco))
        {
            ana.Categorias.Add(new Categoria { Nome = "Lazer" });
            ana.SaveChanges();
        }

        using var bruno = BancoEmMemoria.Criar("bruno", banco);
        using var anonimo = BancoEmMemoria.Criar(null, banco);

        Assert.Empty(bruno.Categorias);
        Assert.Empty(anonimo.Categorias);
        // Bruno pode ter uma categoria com o mesmo nome (o nome é único por usuário)
        bruno.Categorias.Add(new Categoria { Nome = "Lazer" });
        bruno.SaveChanges();
        Assert.Single(bruno.Categorias);
    }

    [Fact]
    public void ODonoDeUmRegistroNuncaMuda()
    {
        using var ctx = BancoEmMemoria.Criar("ana");
        var categoria = new Categoria { Nome = "Lazer" };
        ctx.Categorias.Add(categoria);
        ctx.SaveChanges();

        categoria.UsuarioId = "bruno";
        ctx.SaveChanges();
        ctx.ChangeTracker.Clear();

        Assert.Equal("ana", ctx.Categorias.Single().UsuarioId);
    }

    [Fact]
    public void Status_EhSalvoComoTexto()
    {
        using var ctx = BancoEmMemoria.Criar();
        var prop = ctx.Model.FindEntityType(typeof(Lancamento))!.FindProperty(nameof(Lancamento.Status))!;

        Assert.Equal(typeof(string), prop.GetTypeMapping().Converter!.ProviderClrType);
        Assert.Equal(20, prop.GetMaxLength());
    }

    [Theory]
    [InlineData(typeof(MesReferencia), new[] { "UsuarioId", "Ano", "Mes" })]
    [InlineData(typeof(Categoria), new[] { "UsuarioId", "Nome" })]
    [InlineData(typeof(Configuracao), new[] { "UsuarioId" })]
    public void IndicesUnicos_SaoPorUsuario(Type entidade, string[] colunas)
    {
        using var ctx = BancoEmMemoria.Criar();
        var idx = Assert.Single(ctx.Model.FindEntityType(entidade)!.GetIndexes(), i => i.IsUnique);

        Assert.Equal(colunas, idx.Properties.Select(p => p.Name));
    }

    [Theory]
    [InlineData(typeof(Categoria), DeleteBehavior.NoAction)]
    [InlineData(typeof(MesReferencia), DeleteBehavior.Cascade)]
    [InlineData(typeof(Parcelamento), DeleteBehavior.SetNull)]
    public void Lancamento_RegrasDeExclusaoDasRelacoes(Type principal, DeleteBehavior esperado)
    {
        using var ctx = BancoEmMemoria.Criar();
        var fk = ctx.Model.FindEntityType(typeof(Lancamento))!
            .GetForeignKeys()
            .Single(f => f.PrincipalEntityType.ClrType == principal);

        Assert.Equal(esperado, fk.DeleteBehavior);
    }

    [Fact]
    public void Lancamento_PodeSerSalvoECarregadoComRelacoes()
    {
        using var ctx = BancoEmMemoria.Criar();
        BancoEmMemoria.CriarDadosIniciais(ctx);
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
