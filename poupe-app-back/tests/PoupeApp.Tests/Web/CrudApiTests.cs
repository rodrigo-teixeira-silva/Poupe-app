using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace PoupeApp.Tests.Web;

// CRUD de cada entidade pela API real (em memória): rotas, status HTTP, JSON e validações principais
public class CrudApiTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static StringContent Json(string corpo) => new(corpo, Encoding.UTF8, "application/json");

    private static async Task<JsonElement> Ler(HttpResponseMessage resposta, HttpStatusCode esperado)
    {
        var corpo = await resposta.Content.ReadAsStringAsync(Ct);
        Assert.True(resposta.StatusCode == esperado, $"Esperado {(int)esperado}, veio {(int)resposta.StatusCode}: {corpo}");
        return corpo.Length == 0 ? default : JsonDocument.Parse(corpo).RootElement.Clone();
    }

    private static async Task<int> CriarMes(HttpClient client, int ano, int mes)
    {
        var json = await Ler(await client.PostAsync("/api/meses", Json($$"""{"ano":{{ano}},"mes":{{mes}},"rendaExtra":500,"valoresAParte":100}"""), Ct), HttpStatusCode.Created);
        return json.GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Categorias_CriarAtualizarExcluir()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();

        var criada = await Ler(await client.PostAsync("/api/categorias", Json("""{"nome":"Lazer"}"""), Ct), HttpStatusCode.Created);
        var id = criada.GetProperty("id").GetInt32();

        var atualizada = await Ler(await client.PutAsync($"/api/categorias/{id}", Json("""{"nome":"Lazer e viagens"}"""), Ct), HttpStatusCode.OK);
        Assert.Equal("Lazer e viagens", atualizada.GetProperty("nome").GetString());

        await Ler(await client.PutAsync("/api/categorias/1", Json("""{"nome":"Contas"}"""), Ct), HttpStatusCode.Conflict);

        await Ler(await client.DeleteAsync($"/api/categorias/{id}", Ct), HttpStatusCode.NoContent);
        await Ler(await client.GetAsync($"/api/categorias/{id}", Ct), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Meses_CriarListarAtualizarExcluir()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();

        await Ler(await client.PutAsync("/api/configuracao", Json("""{"rendaMensalBase":6000,"percentualAlerta":0.9}"""), Ct), HttpStatusCode.OK);
        var id = await CriarMes(client, 2026, 3);
        var mes = await Ler(await client.GetAsync($"/api/meses/{id}", Ct), HttpStatusCode.OK);
        // Sem rendaBase no request: copiou a da Configuração (6000)
        Assert.Equal(6000m, mes.GetProperty("rendaBase").GetDecimal());
        Assert.Equal(6500m, mes.GetProperty("totalRenda").GetDecimal());

        await Ler(await client.PostAsync("/api/meses", Json("""{"ano":2026,"mes":3}"""), Ct), HttpStatusCode.Conflict);
        await Ler(await client.PostAsync("/api/meses", Json("""{"ano":2026,"mes":13}"""), Ct), HttpStatusCode.BadRequest);

        await CriarMes(client, 2025, 12);
        var de2026 = await Ler(await client.GetAsync("/api/meses?ano=2026", Ct), HttpStatusCode.OK);
        Assert.Equal(1, de2026.GetArrayLength());

        var atualizado = await Ler(await client.PutAsync($"/api/meses/{id}", Json("""{"rendaBase":7000,"rendaExtra":0,"valoresAParte":0}"""), Ct), HttpStatusCode.OK);
        Assert.Equal(7000m, atualizado.GetProperty("totalRenda").GetDecimal());

        await Ler(await client.DeleteAsync($"/api/meses/{id}", Ct), HttpStatusCode.NoContent);
        await Ler(await client.GetAsync($"/api/meses/{id}", Ct), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Lancamentos_CicloCompleto_ComParcelaEStatus()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();
        var mesId = await CriarMes(client, 2026, 1);
        var parcelamento = await Ler(await client.PostAsync("/api/parcelamentos",
            Json("""{"descricao":"TV","valorParcela":400,"numeroParcelas":10,"primeiraParcela":"2025-11-01"}"""), Ct), HttpStatusCode.Created);
        var parcelamentoId = parcelamento.GetProperty("id").GetInt32();

        // Status enviado como texto
        var criado = await Ler(await client.PostAsync("/api/lancamentos", Json($$"""
            {"descricao":"TV","valor":400,"status":"Pendente","mesReferenciaId":{{mesId}},"categoriaId":9,
             "parcelamentoId":{{parcelamentoId}},"numeroParcela":3}
            """), Ct), HttpStatusCode.Created);
        var id = criado.GetProperty("id").GetInt32();
        Assert.Equal("3/10", criado.GetProperty("parcela").GetString());
        Assert.Equal("Parcelamentos", criado.GetProperty("categoria").GetString());

        var doMes = await Ler(await client.GetAsync($"/api/meses/{mesId}/lancamentos", Ct), HttpStatusCode.OK);
        Assert.Equal(1, doMes.GetArrayLength());

        var mes = await Ler(await client.GetAsync($"/api/meses/{mesId}", Ct), HttpStatusCode.OK);
        Assert.Equal(400m, mes.GetProperty("pendente").GetDecimal());

        var pago = await Ler(await client.PatchAsync($"/api/lancamentos/{id}/status", Json("""{"status":"Pago"}"""), Ct), HttpStatusCode.OK);
        Assert.Equal("Pago", pago.GetProperty("status").GetString());

        var atualizado = await Ler(await client.PutAsync($"/api/lancamentos/{id}", Json($$"""
            {"descricao":"TV nova","valor":450,"status":"Pago","mesReferenciaId":{{mesId}},"categoriaId":7}
            """), Ct), HttpStatusCode.OK);
        Assert.Equal("Compras", atualizado.GetProperty("categoria").GetString());
        Assert.Equal(JsonValueKind.Null, atualizado.GetProperty("parcelamentoId").ValueKind);

        await Ler(await client.DeleteAsync($"/api/lancamentos/{id}", Ct), HttpStatusCode.NoContent);
        await Ler(await client.GetAsync($"/api/lancamentos/{id}", Ct), HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("""{"descricao":"","valor":10,"mesReferenciaId":{MES},"categoriaId":1}""")]                       // descrição vazia
    [InlineData("""{"descricao":"X","valor":-1,"mesReferenciaId":{MES},"categoriaId":1}""")]                      // valor negativo
    [InlineData("""{"descricao":"X","valor":10,"mesReferenciaId":999,"categoriaId":1}""")]                        // mês inexistente
    [InlineData("""{"descricao":"X","valor":10,"mesReferenciaId":{MES},"categoriaId":999}""")]                    // categoria inexistente
    [InlineData("""{"descricao":"X","valor":10,"mesReferenciaId":{MES},"categoriaId":1,"parcelamentoId":999}""")] // parcelamento inexistente
    [InlineData("""{"descricao":"X","valor":10,"mesReferenciaId":{MES},"categoriaId":1,"status":"Talvez"}""")]    // status inválido
    public async Task Lancamentos_DadosInvalidos_Retornam400(string corpo)
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();
        var mesId = await CriarMes(client, 2026, 2);

        var resposta = await client.PostAsync("/api/lancamentos", Json(corpo.Replace("{MES}", mesId.ToString())), Ct);

        await Ler(resposta, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Parcelamentos_CriarAtualizarExcluir()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();

        // O dia é ignorado: a primeira parcela vira o dia 1 do mês
        var criado = await Ler(await client.PostAsync("/api/parcelamentos",
            Json("""{"descricao":"Viagem","valorParcela":625,"numeroParcelas":8,"primeiraParcela":"2026-01-15"}"""), Ct), HttpStatusCode.Created);
        var id = criado.GetProperty("id").GetInt32();
        Assert.Equal("2026-01-01", criado.GetProperty("primeiraParcela").GetString());
        Assert.Equal("2026-08-01", criado.GetProperty("ultimaParcela").GetString());
        Assert.Equal(5000m, criado.GetProperty("valorTotal").GetDecimal());

        await Ler(await client.PostAsync("/api/parcelamentos",
            Json("""{"descricao":"X","valorParcela":10,"numeroParcelas":0,"primeiraParcela":"2026-01-01"}"""), Ct), HttpStatusCode.BadRequest);

        var atualizado = await Ler(await client.PutAsync($"/api/parcelamentos/{id}",
            Json("""{"descricao":"Viagem","valorParcela":700,"numeroParcelas":8,"primeiraParcela":"2026-01-01"}"""), Ct), HttpStatusCode.OK);
        Assert.Equal(5600m, atualizado.GetProperty("valorTotal").GetDecimal());

        var lista = await Ler(await client.GetAsync("/api/parcelamentos", Ct), HttpStatusCode.OK);
        Assert.Equal(1, lista.GetArrayLength());

        await Ler(await client.DeleteAsync($"/api/parcelamentos/{id}", Ct), HttpStatusCode.NoContent);
        await Ler(await client.GetAsync($"/api/parcelamentos/{id}", Ct), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Configuracao_ObterEAtualizar()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();

        var atual = await Ler(await client.GetAsync("/api/configuracao", Ct), HttpStatusCode.OK);
        // Usuário novo: dados iniciais com renda 0 e alerta de 90%
        Assert.Equal(0m, atual.GetProperty("rendaMensalBase").GetDecimal());
        Assert.Equal(0.9m, atual.GetProperty("percentualAlerta").GetDecimal());

        var nova = await Ler(await client.PutAsync("/api/configuracao", Json("""{"rendaMensalBase":7000,"percentualAlerta":0.85}"""), Ct), HttpStatusCode.OK);
        Assert.Equal(7000m, nova.GetProperty("rendaMensalBase").GetDecimal());

        await Ler(await client.PutAsync("/api/configuracao", Json("""{"rendaMensalBase":7000,"percentualAlerta":1.5}"""), Ct), HttpStatusCode.BadRequest);
    }
}
