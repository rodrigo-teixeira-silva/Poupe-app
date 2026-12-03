using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace PoupeApp.Tests.Web;

// Login (Identity) e isolamento: cada usuário só vê e altera os próprios dados
public class AutenticacaoTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static StringContent Json(string corpo) => new(corpo, Encoding.UTF8, "application/json");

    private static async Task<JsonElement> Ler(HttpResponseMessage resposta, HttpStatusCode esperado)
    {
        var corpo = await resposta.Content.ReadAsStringAsync(Ct);
        Assert.True(resposta.StatusCode == esperado, $"Esperado {(int)esperado}, veio {(int)resposta.StatusCode}: {corpo}");
        return corpo.Length == 0 ? default : JsonDocument.Parse(corpo).RootElement.Clone();
    }

    [Theory]
    [InlineData("/api/categorias")]
    [InlineData("/api/meses")]
    [InlineData("/api/lancamentos?ano=2026")]
    [InlineData("/api/parcelamentos")]
    [InlineData("/api/configuracao")]
    public async Task SemToken_Retorna401EmProblemDetails(string rota)
    {
        using var api = new ApiFactory();
        var resposta = await api.CriarClienteAnonimo().GetAsync(rota, Ct);

        var json = await Ler(resposta, HttpStatusCode.Unauthorized);
        Assert.Equal("Não autenticado", json.GetProperty("title").GetString());
    }

    [Fact]
    public async Task UsuarioNovo_ComecaComCategoriasEConfiguracaoPadrao()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();

        var categorias = await Ler(await client.GetAsync("/api/categorias", Ct), HttpStatusCode.OK);
        var config = await Ler(await client.GetAsync("/api/configuracao", Ct), HttpStatusCode.OK);

        Assert.Equal(10, categorias.GetArrayLength());
        Assert.Equal(0m, config.GetProperty("rendaMensalBase").GetDecimal());
    }

    // O app faz várias chamadas em paralelo ao abrir: os dados iniciais devem ser criados uma única vez
    [Fact]
    public async Task PrimeiroAcessoComChamadasEmParalelo_CriaDadosIniciaisUmaVezSo()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();

        var respostas = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => client.GetAsync("/api/categorias", Ct)));

        Assert.All(respostas, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var categorias = await Ler(await client.GetAsync("/api/categorias", Ct), HttpStatusCode.OK);
        Assert.Equal(10, categorias.GetArrayLength());
    }

    [Fact]
    public async Task LoginComSenhaErrada_Retorna401EmPortugues()
    {
        using var api = new ApiFactory();
        await api.CriarClienteAsync("ana@teste.poupe");

        var resposta = await api.CriarClienteAnonimo().PostAsync("/api/auth/login", Json("""{"email":"ana@teste.poupe","password":"Errada123"}"""), Ct);

        var json = await Ler(resposta, HttpStatusCode.Unauthorized);
        Assert.Equal("E-mail ou senha inválidos.", json.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task CadastroComSenhaFraca_Retorna400ComMensagensEmPortugues()
    {
        using var api = new ApiFactory();

        var resposta = await api.CriarClienteAnonimo().PostAsync("/api/auth/register", Json("""{"email":"ana@teste.poupe","password":"abc"}"""), Ct);

        var json = await Ler(resposta, HttpStatusCode.BadRequest);
        var mensagens = json.GetProperty("errors").EnumerateObject().SelectMany(e => e.Value.EnumerateArray()).Select(m => m.GetString()).ToList();
        Assert.Contains("A senha deve ter pelo menos 8 caracteres.", mensagens);
        Assert.Contains("A senha deve ter pelo menos um número.", mensagens);
    }

    [Fact]
    public async Task CadastroComEmailRepetido_Retorna400()
    {
        using var api = new ApiFactory();
        await api.CriarClienteAsync("ana@teste.poupe");

        var resposta = await api.CriarClienteAnonimo().PostAsync("/api/auth/register", Json("""{"email":"ana@teste.poupe","password":"Senha123"}"""), Ct);

        var json = await Ler(resposta, HttpStatusCode.BadRequest);
        Assert.Contains("já está cadastrado", json.GetProperty("errors").ToString());
    }

    [Fact]
    public async Task CadaUsuarioSoVeEAlteraOsProprioDados()
    {
        using var api = new ApiFactory();
        var ana = await api.CriarClienteAsync();
        var bruno = await api.CriarClienteAsync();

        var lazer = await Ler(await ana.PostAsync("/api/categorias", Json("""{"nome":"Lazer"}"""), Ct), HttpStatusCode.Created);
        var idLazer = lazer.GetProperty("id").GetInt32();
        var mes = await Ler(await ana.PostAsync("/api/meses", Json("""{"ano":2026,"mes":5,"rendaExtra":0,"valoresAParte":0}"""), Ct), HttpStatusCode.Created);
        var idMes = mes.GetProperty("id").GetInt32();

        // Bruno não enxerga os dados da Ana...
        var categoriasBruno = await Ler(await bruno.GetAsync("/api/categorias", Ct), HttpStatusCode.OK);
        Assert.DoesNotContain(categoriasBruno.EnumerateArray(), c => c.GetProperty("nome").GetString() == "Lazer");
        Assert.Equal(0, (await Ler(await bruno.GetAsync("/api/meses", Ct), HttpStatusCode.OK)).GetArrayLength());
        await Ler(await bruno.GetAsync($"/api/categorias/{idLazer}", Ct), HttpStatusCode.NotFound);

        // ...nem consegue alterar ou excluir
        await Ler(await bruno.PutAsync($"/api/categorias/{idLazer}", Json("""{"nome":"Hack"}"""), Ct), HttpStatusCode.NotFound);
        await Ler(await bruno.DeleteAsync($"/api/meses/{idMes}", Ct), HttpStatusCode.NotFound);
        // ...nem lançar no mês dela
        await Ler(await bruno.PostAsync("/api/lancamentos", Json($$"""{"descricao":"X","valor":1,"mesReferenciaId":{{idMes}},"categoriaId":1}"""), Ct), HttpStatusCode.BadRequest);

        // Cada um pode ter o mesmo nome de categoria e o mesmo mês
        await Ler(await bruno.PostAsync("/api/categorias", Json("""{"nome":"Lazer"}"""), Ct), HttpStatusCode.Created);
        await Ler(await bruno.PostAsync("/api/meses", Json("""{"ano":2026,"mes":5,"rendaExtra":0,"valoresAParte":0}"""), Ct), HttpStatusCode.Created);

        // E os dados da Ana continuam intactos
        Assert.Equal("Lazer", (await Ler(await ana.GetAsync($"/api/categorias/{idLazer}", Ct), HttpStatusCode.OK)).GetProperty("nome").GetString());
    }
}
