using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using PoupeApp.Application.Lancamentos;

namespace PoupeApp.Tests.Web;

public class LancamentosControllerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static StringContent Json(string corpo) => new(corpo, Encoding.UTF8, "application/json");

    private static async Task<int> Id(HttpResponseMessage resposta)
    {
        Assert.True(resposta.IsSuccessStatusCode, await resposta.Content.ReadAsStringAsync(Ct));
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetInt32();
    }

    // Cria (pela API) o mês 01/2026, o parcelamento TV (10x desde 11/2025) e o lançamento da parcela 3
    private static async Task<int> CriarLancamento(HttpClient client)
    {
        var mes = await Id(await client.PostAsync("/api/meses", Json("""{"ano":2026,"mes":1,"rendaExtra":0,"valoresAParte":0}"""), Ct));
        var tv = await Id(await client.PostAsync("/api/parcelamentos",
            Json("""{"descricao":"TV","valorParcela":400,"numeroParcelas":10,"primeiraParcela":"2025-11-01"}"""), Ct));
        return await Id(await client.PostAsync("/api/lancamentos", Json($$"""
            {"descricao":"TV","valor":400,"status":"Pago","mesReferenciaId":{{mes}},"categoriaId":9,"parcelamentoId":{{tv}},"numeroParcela":3}
            """), Ct));
    }

    [Fact]
    public async Task ObterPorId_Existente_Retorna200ComOsDados()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();
        var id = await CriarLancamento(client);

        var resposta = await client.GetAsync($"/api/lancamentos/{id}", Ct);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var dto = await resposta.Content.ReadFromJsonAsync<LancamentoDto>(Ct);
        Assert.NotNull(dto);
        Assert.Equal(id, dto.Id);
        Assert.Equal("TV", dto.Descricao);
        Assert.Equal(400m, dto.Valor);
        Assert.Equal("Pago", dto.Status);
        Assert.Equal((2026, 1), (dto.Ano, dto.Mes));
        Assert.Equal("Parcelamentos", dto.Categoria);
        Assert.Equal("3/10", dto.Parcela);
    }

    [Fact]
    public async Task ListarPorAno_TrazOsLancamentosDoAnoNumaChamada()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();
        await CriarLancamento(client);

        var de2026 = await client.GetFromJsonAsync<List<LancamentoDto>>("/api/lancamentos?ano=2026", Ct);
        var de2025 = await client.GetFromJsonAsync<List<LancamentoDto>>("/api/lancamentos?ano=2025", Ct);

        Assert.Single(de2026!);
        Assert.Empty(de2025!);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/lancamentos?ano=1999", Ct)).StatusCode);
    }

    [Fact]
    public async Task ObterPorId_Inexistente_Retorna404PeloTratamentoGlobal()
    {
        using var api = new ApiFactory();
        var resposta = await (await api.CriarClienteAsync()).GetAsync("/api/lancamentos/999", Ct);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal("Lançamento 999 não encontrado.", json.GetProperty("detail").GetString());
    }
}
