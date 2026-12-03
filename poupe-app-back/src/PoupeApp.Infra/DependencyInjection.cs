using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Infra.Persistence;
using PoupeApp.Infra.Persistence.Repositories;

namespace PoupeApp.Infra;

public static class DependencyInjection
{
    // Registra o banco (PostgreSQL), o Unit of Work e os repositórios
    public static IServiceCollection AddInfra(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection não configurada.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        services.AddScoped<IMesReferenciaRepository, MesReferenciaRepository>();
        services.AddScoped<ILancamentoRepository, LancamentoRepository>();
        services.AddScoped<IParcelamentoRepository, ParcelamentoRepository>();
        services.AddScoped<IConfiguracaoRepository, ConfiguracaoRepository>();

        return services;
    }
}
