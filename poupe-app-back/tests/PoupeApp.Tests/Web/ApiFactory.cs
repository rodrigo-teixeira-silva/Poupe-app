using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PoupeApp.Infra.Persistence;

namespace PoupeApp.Tests.Web;

// Sobe a API inteira em memória (sem porta e sem PostgreSQL) para testes de integração.
// O banco é trocado por um InMemory; `servicos` permite trocar dependências.
// CriarClienteAsync() cadastra um usuário novo e devolve um cliente já autenticado (token).
public sealed class ApiFactory(string ambiente = "Development", Action<IServiceCollection>? servicos = null)
    : WebApplicationFactory<Program>
{
    public const string Senha = "Senha123";

    private readonly string _nomeBanco = Guid.NewGuid().ToString();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(ambiente);
        builder.ConfigureTestServices(services =>
        {
            // Remove o Npgsql registrado pelo AddInfra e usa o banco em memória
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_nomeBanco));

            servicos?.Invoke(services);
        });
    }

    // Cliente sem login
    public HttpClient CriarClienteAnonimo() => CreateClient();

    // Cadastra (POST /api/auth/register), faz login e devolve o cliente com o token no cabeçalho
    public async Task<HttpClient> CriarClienteAsync(string? email = null)
    {
        email ??= $"usuario-{Guid.NewGuid():N}@teste.poupe";
        var client = CreateClient();

        var cadastro = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Senha }, Ct);
        cadastro.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Senha }, Ct);
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("accessToken").GetString();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
