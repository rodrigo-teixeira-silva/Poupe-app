using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PoupeApp.Application.Categorias;
using PoupeApp.Application.Configuracoes;
using PoupeApp.Application.Lancamentos;
using PoupeApp.Application.Meses;
using PoupeApp.Application.Parcelamentos;
using PoupeApp.Application.Usuarios;

namespace PoupeApp.Application;

public static class DependencyInjection
{
    // Registra os serviços (casos de uso) da camada de aplicação
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Relógio do sistema; nos testes, pode ser trocado por um relógio fixo
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ICategoriaService, CategoriaService>();
        services.AddScoped<IMesReferenciaService, MesReferenciaService>();
        services.AddScoped<ILancamentoService, LancamentoService>();
        services.AddScoped<IParcelamentoService, ParcelamentoService>();
        services.AddScoped<IConfiguracaoService, ConfiguracaoService>();
        services.AddScoped<IDadosIniciaisService, DadosIniciaisService>();
        return services;
    }
}
