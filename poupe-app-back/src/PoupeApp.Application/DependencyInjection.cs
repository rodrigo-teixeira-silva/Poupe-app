using Microsoft.Extensions.DependencyInjection;
using PoupeApp.Application.Categorias;

namespace PoupeApp.Application;

public static class DependencyInjection
{
    // Registra os serviços (casos de uso) da camada de aplicação
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICategoriaService, CategoriaService>();
        return services;
    }
}
