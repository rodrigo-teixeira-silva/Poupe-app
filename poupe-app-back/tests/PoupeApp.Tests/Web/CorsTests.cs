using System.Net;

namespace PoupeApp.Tests.Web;

// CORS: só as origens de "Cors:OrigensPermitidas" (appsettings.Development.json) podem chamar a API pelo navegador
public class CorsTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static HttpRequestMessage Preflight(string origem)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/categorias");
        request.Headers.Add("Origin", origem);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        return request;
    }

    [Theory]
    [InlineData("http://localhost:8081")]  // Expo Web (Metro)
    [InlineData("http://localhost:19006")] // Expo Web (versões antigas)
    public async Task OrigemDoExpoWeb_EhPermitida(string origem)
    {
        using var api = new ApiFactory();
        var resposta = await api.CriarClienteAnonimo().SendAsync(Preflight(origem), Ct);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal(origem, Assert.Single(resposta.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task OutraOrigem_NaoRecebeCabecalhoCors()
    {
        using var api = new ApiFactory();
        var resposta = await api.CriarClienteAnonimo().SendAsync(Preflight("https://site-qualquer.com"), Ct);

        Assert.False(resposta.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
