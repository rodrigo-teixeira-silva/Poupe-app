using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;
using PoupeApp.Web.ErrorHandling;

namespace PoupeApp.Tests.Web;

// Testa o tratamento global de erros pela API real (pipeline completo do ASP.NET)
public class TratamentoDeErrosTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Toda resposta de erro deve ser ProblemDetails com título em português, traceId e instance
    private static async Task<JsonElement> LerProblema(HttpResponseMessage resposta, HttpStatusCode status, string titulo)
    {
        Assert.Equal(status, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal((int)status, json.GetProperty("status").GetInt32());
        Assert.Equal(titulo, json.GetProperty("title").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("traceId").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("instance").GetString()));
        return json;
    }

    private static StringContent Json(string corpo) => new(corpo, Encoding.UTF8, "application/json");

    [Fact]
    public async Task NotFoundException_Vira404()
    {
        using var api = new ApiFactory();
        var resposta = await (await api.CriarClienteAsync()).GetAsync("/api/categorias/999", Ct);

        var json = await LerProblema(resposta, HttpStatusCode.NotFound, "Não encontrado");
        Assert.Equal("Categoria 999 não encontrada.", json.GetProperty("detail").GetString());
        Assert.Equal("GET /api/categorias/999", json.GetProperty("instance").GetString());
    }

    [Fact]
    public async Task ValidationException_Vira400()
    {
        using var api = new ApiFactory();
        var resposta = await (await api.CriarClienteAsync()).PostAsync("/api/categorias", Json("""{"nome":"  "}"""), Ct);

        var json = await LerProblema(resposta, HttpStatusCode.BadRequest, "Dados inválidos");
        Assert.Equal("O campo Nome é obrigatório.", json.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task ConflictException_Vira409()
    {
        using var api = new ApiFactory();
        var resposta = await (await api.CriarClienteAsync()).PostAsync("/api/categorias", Json("""{"nome":"moradia"}"""), Ct);

        var json = await LerProblema(resposta, HttpStatusCode.Conflict, "Conflito");
        Assert.Contains("Já existe uma categoria", json.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task JsonMalformado_Vira400ComErrosDeValidacao()
    {
        using var api = new ApiFactory();
        var resposta = await (await api.CriarClienteAsync()).PostAsync("/api/categorias", Json("{nome:"), Ct);

        var json = await LerProblema(resposta, HttpStatusCode.BadRequest, "Dados inválidos");
        Assert.True(json.TryGetProperty("errors", out _));
    }

    [Fact]
    public async Task RotaInexistente_Vira404EmProblemDetails()
    {
        using var api = new ApiFactory();
        var resposta = await (await api.CriarClienteAsync()).GetAsync("/api/nao-existe", Ct);

        await LerProblema(resposta, HttpStatusCode.NotFound, "Não encontrado");
    }

    [Fact]
    public async Task MetodoNaoPermitido_Vira405EmProblemDetails()
    {
        using var api = new ApiFactory();
        var resposta = await (await api.CriarClienteAsync()).DeleteAsync("/api/categorias", Ct);

        await LerProblema(resposta, HttpStatusCode.MethodNotAllowed, "Método não permitido");
    }

    [Fact]
    public async Task ErroInesperado_EmProducao_Vira500SemVazarDetalhes()
    {
        using var api = new ApiFactory("Production", TrocarRepositorioPorUmQueFalha);
        var resposta = await (await api.CriarClienteAsync()).GetAsync("/api/categorias", Ct);

        var json = await LerProblema(resposta, HttpStatusCode.InternalServerError, "Erro interno do servidor");
        Assert.Equal(GlobalExceptionHandler.MensagemErroInesperado, json.GetProperty("detail").GetString());
        Assert.False(json.TryGetProperty("exception", out _));
        Assert.DoesNotContain(RepositorioQueFalha.MensagemInterna, await resposta.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task ErroInesperado_EmDesenvolvimento_IncluiDetalhesTecnicos()
    {
        using var api = new ApiFactory("Development", TrocarRepositorioPorUmQueFalha);
        var resposta = await (await api.CriarClienteAsync()).GetAsync("/api/categorias", Ct);

        var json = await LerProblema(resposta, HttpStatusCode.InternalServerError, "Erro interno do servidor");
        var exception = json.GetProperty("exception");
        Assert.Equal(typeof(InvalidOperationException).FullName, exception.GetProperty("type").GetString());
        Assert.Equal(RepositorioQueFalha.MensagemInterna, exception.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ClienteQueAceitaSoHtml_RecebeJsonMesmoAssim()
    {
        using var api = new ApiFactory();
        var client = await api.CriarClienteAsync();
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));

        var resposta = await client.GetAsync("/api/categorias/999", Ct);

        await LerProblema(resposta, HttpStatusCode.NotFound, "Não encontrado");
    }

    [Fact]
    public async Task RequisicaoValida_NaoEhAfetada()
    {
        using var api = new ApiFactory();
        var resposta = await (await api.CriarClienteAsync()).GetAsync("/api/categorias/1", Ct);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("application/json", resposta.Content.Headers.ContentType?.MediaType);
    }

    private static void TrocarRepositorioPorUmQueFalha(IServiceCollection services)
    {
        services.RemoveAll<ICategoriaRepository>();
        services.AddScoped<ICategoriaRepository, RepositorioQueFalha>();
    }

    private sealed class RepositorioQueFalha : ICategoriaRepository
    {
        public const string MensagemInterna = "detalhe interno que não pode vazar";

        public Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(MensagemInterna);
        public Task<Categoria?> ObterPorIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(MensagemInterna);
        public Task<bool> ExisteAsync(int id, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(MensagemInterna);
        public Task<bool> ExisteComNomeAsync(string nome, int? ignorarId = null, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(MensagemInterna);
        public Task<bool> EmUsoAsync(int id, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(MensagemInterna);
        public Task<Categoria?> ObterPorNomeAsync(string nome, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(MensagemInterna);
        public void Adicionar(Categoria entidade) => throw new InvalidOperationException(MensagemInterna);
        public void Remover(Categoria entidade) => throw new InvalidOperationException(MensagemInterna);
    }
}
