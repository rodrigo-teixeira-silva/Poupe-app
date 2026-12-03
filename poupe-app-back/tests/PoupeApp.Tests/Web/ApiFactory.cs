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
// O banco é trocado por um InMemory já com os seeds; `servicos` permite trocar dependências.
public sealed class ApiFactory(string ambiente = "Development", Action<IServiceCollection>? servicos = null)
    : WebApplicationFactory<Program>
{
    private readonly string _nomeBanco = Guid.NewGuid().ToString();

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

    public HttpClient CriarCliente()
    {
        var client = CreateClient();
        using var scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
        return client;
    }
}
