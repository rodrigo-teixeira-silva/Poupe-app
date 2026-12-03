using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace PoupeApp.Tests.Web;

// Geração de lançamentos a partir de um parcelamento e as validações de parcela
public class ParcelamentosRegrasTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static StringContent Json(string corpo) => new(corpo, Encoding.UTF8, "application/json");

    private static async Task<JsonElement> Ler(HttpResponseMessage resposta, HttpStatusCode esperado)
    {
        var corpo = await resposta.Content.ReadAsStringAsync(Ct);
        Assert.True(resposta.StatusCode == esperado, $"Esperado {(int)esperado}, veio {(int)resposta.StatusCode}: {corpo}");
        return corpo.Length == 0 ? default : JsonDocument.Parse(corpo).RootElement.Clone();
    }

    private static async Task<int> CriarParcelamento(HttpClient client, string descricao, int parcelas, string primeira)
    {
        var json = await Ler(await client.PostAsync("/api/parcelamentos", Json($$"""
            {"descricao":"{{descricao}}","valorParcela":100,"numeroParcelas":{{parcelas}},"primeiraParcela":"{{primeira}}"}
            """), Ct), HttpStatusCode.Created);
        return json.GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task GerarLancamentos_CriaUmaParcelaPorMesECriaOsMesesQueFaltam()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();
        await Ler(await client.PostAsync("/api/meses", Json("""{"ano":2026,"mes":12,"rendaExtra":0,"valoresAParte":0}"""), Ct), HttpStatusCode.Created);
        var id = await CriarParcelamento(client, "Geladeira", 3, "2026-12-01"); // dez/26, jan/27, fev/27

        var resultado = await Ler(await client.PostAsync($"/api/parcelamentos/{id}/lancamentos", null, Ct), HttpStatusCode.OK);

        Assert.Equal(3, resultado.GetProperty("lancamentosCriados").GetInt32());
        Assert.Equal(2, resultado.GetProperty("mesesCriados").GetInt32()); // dezembro já existia
        var lancamentos = await Ler(await client.GetAsync("/api/lancamentos", Ct), HttpStatusCode.OK);
        var parcelas = lancamentos.EnumerateArray().Select(l => $"{l.GetProperty("parcela").GetString()} {l.GetProperty("mes").GetInt32():00}/{l.GetProperty("ano").GetInt32()}").ToList();
        Assert.Equal(["1/3 12/2026", "2/3 01/2027", "3/3 02/2027"], parcelas);
        Assert.All(lancamentos.EnumerateArray(), l =>
        {
            Assert.Equal("Pendente", l.GetProperty("status").GetString());
            Assert.Equal("Parcelamentos", l.GetProperty("categoria").GetString()); // categoria padrão
        });
    }

    [Fact]
    public async Task GerarLancamentos_DeNovo_NaoDuplica()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();
        var id = await CriarParcelamento(client, "Sofá", 4, "2026-01-01");

        await Ler(await client.PostAsync($"/api/parcelamentos/{id}/lancamentos", null, Ct), HttpStatusCode.OK);
        var segunda = await Ler(await client.PostAsync($"/api/parcelamentos/{id}/lancamentos", null, Ct), HttpStatusCode.OK);

        Assert.Equal(0, segunda.GetProperty("lancamentosCriados").GetInt32());
        Assert.Equal(4, segunda.GetProperty("parcelasQueJaExistiam").GetInt32());
        Assert.Equal(4, (await Ler(await client.GetAsync("/api/lancamentos", Ct), HttpStatusCode.OK)).GetArrayLength());
    }

    [Fact]
    public async Task GerarLancamentos_ComCategoriaInformada()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();
        var id = await CriarParcelamento(client, "Curso", 2, "2026-03-01");

        await Ler(await client.PostAsync($"/api/parcelamentos/{id}/lancamentos", Json("""{"categoriaId":5}"""), Ct), HttpStatusCode.OK);

        var lancamentos = await Ler(await client.GetAsync("/api/lancamentos", Ct), HttpStatusCode.OK);
        Assert.All(lancamentos.EnumerateArray(), l => Assert.Equal("Educação", l.GetProperty("categoria").GetString()));
    }

    [Fact]
    public async Task MesmaParcelaDuasVezes_Retorna409()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();
        var id = await CriarParcelamento(client, "TV", 10, "2025-11-01");
        var jan = (await Ler(await client.PostAsync("/api/meses", Json("""{"ano":2026,"mes":1,"rendaExtra":0,"valoresAParte":0}"""), Ct), HttpStatusCode.Created)).GetProperty("id").GetInt32();
        var corpo = $$"""{"descricao":"TV","valor":100,"mesReferenciaId":{{jan}},"categoriaId":9,"parcelamentoId":{{id}},"numeroParcela":3}""";

        var primeira = await Ler(await client.PostAsync("/api/lancamentos", Json(corpo), Ct), HttpStatusCode.Created);
        var repetida = await Ler(await client.PostAsync("/api/lancamentos", Json(corpo), Ct), HttpStatusCode.Conflict);

        Assert.Contains("já tem um lançamento", repetida.GetProperty("detail").GetString());
        // Editar o próprio lançamento (mesma parcela) continua permitido
        await Ler(await client.PutAsync($"/api/lancamentos/{primeira.GetProperty("id").GetInt32()}", Json(corpo.Replace("\"valor\":100", "\"valor\":120")), Ct), HttpStatusCode.OK);
    }

    [Fact]
    public async Task ParcelaNoMesErrado_Retorna400()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();
        var id = await CriarParcelamento(client, "TV", 10, "2025-11-01"); // parcela 3 cai em 01/2026
        var fev = (await Ler(await client.PostAsync("/api/meses", Json("""{"ano":2026,"mes":2,"rendaExtra":0,"valoresAParte":0}"""), Ct), HttpStatusCode.Created)).GetProperty("id").GetInt32();

        var resposta = await Ler(await client.PostAsync("/api/lancamentos",
            Json($$"""{"descricao":"TV","valor":100,"mesReferenciaId":{{fev}},"categoriaId":9,"parcelamentoId":{{id}},"numeroParcela":3}"""), Ct), HttpStatusCode.BadRequest);

        Assert.Equal("A parcela 3/10 de \"TV\" cai em 01/2026, mas o lançamento está em 02/2026.", resposta.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task FiltrosEPaginacao_DosLancamentos()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();
        var id = await CriarParcelamento(client, "Notebook", 5, "2026-01-01");
        await Ler(await client.PostAsync($"/api/parcelamentos/{id}/lancamentos", null, Ct), HttpStatusCode.OK);
        var mar = (await Ler(await client.GetAsync("/api/lancamentos?ano=2026", Ct), HttpStatusCode.OK))[2].GetProperty("id").GetInt32();
        await Ler(await client.PatchAsync($"/api/lancamentos/{mar}/status", Json("""{"status":"Pago"}"""), Ct), HttpStatusCode.OK);

        var pagina2 = await client.GetAsync("/api/lancamentos?ano=2026&pagina=2&tamanhoPagina=2", Ct);
        var itens = await Ler(pagina2, HttpStatusCode.OK);
        Assert.Equal("5", Assert.Single(pagina2.Headers.GetValues("X-Total-Count")));
        Assert.Equal(["3/5", "4/5"], itens.EnumerateArray().Select(l => l.GetProperty("parcela").GetString()));

        var pagos = await client.GetAsync("/api/lancamentos?status=Pago", Ct);
        Assert.Equal("1", Assert.Single(pagos.Headers.GetValues("X-Total-Count")));
        var educacao = await Ler(await client.GetAsync("/api/lancamentos?categoriaId=5", Ct), HttpStatusCode.OK);
        Assert.Equal(0, educacao.GetArrayLength());

        await Ler(await client.GetAsync("/api/lancamentos?pagina=0", Ct), HttpStatusCode.BadRequest);
        await Ler(await client.GetAsync("/api/lancamentos?pagina=1&tamanhoPagina=1000", Ct), HttpStatusCode.BadRequest);
    }
}
