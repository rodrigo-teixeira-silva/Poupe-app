namespace PoupeApp.Web.ErrorHandling;

// Configuração do tratamento global de erros da API.
// Toda resposta de erro (exceção, validação do model binding, rota inexistente...)
// sai no mesmo formato ProblemDetails, com título em português, traceId e instance.
public static class TratamentoDeErros
{
    private static readonly Dictionary<int, string> Titulos = new()
    {
        [StatusCodes.Status400BadRequest] = "Dados inválidos",
        [StatusCodes.Status401Unauthorized] = "Não autenticado",
        [StatusCodes.Status403Forbidden] = "Acesso negado",
        [StatusCodes.Status404NotFound] = "Não encontrado",
        [StatusCodes.Status405MethodNotAllowed] = "Método não permitido",
        [StatusCodes.Status409Conflict] = "Conflito",
        [StatusCodes.Status413PayloadTooLarge] = "Conteúdo muito grande",
        [StatusCodes.Status415UnsupportedMediaType] = "Tipo de conteúdo não suportado",
        [StatusCodes.Status500InternalServerError] = "Erro interno do servidor",
        [StatusCodes.Status503ServiceUnavailable] = "Serviço indisponível",
    };

    public static IServiceCollection AddTratamentoDeErros(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var problem = context.ProblemDetails;

            if (problem.Status is int status && Titulos.TryGetValue(status, out var titulo))
                problem.Title = titulo;

            // Login recusado pelo Identity ("Failed", "LockedOut"...): mensagem em português
            if (problem.Status == StatusCodes.Status401Unauthorized && context.HttpContext.Request.Path.StartsWithSegments("/api/auth/login"))
                problem.Detail = problem.Detail == "LockedOut"
                    ? "Conta bloqueada temporariamente por excesso de tentativas. Tente mais tarde."
                    : "E-mail ou senha inválidos.";

            // Qual requisição falhou (o traceId já é incluído pelo ASP.NET)
            problem.Instance ??= $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
        });

        services.AddExceptionHandler<GlobalExceptionHandler>();
        return services;
    }

    // Deve ser o primeiro middleware do pipeline, para capturar erros de todos os outros
    public static WebApplication UseTratamentoDeErros(this WebApplication app)
    {
        app.UseExceptionHandler();
        // Respostas de erro sem corpo (rota inexistente, método não permitido...) também viram ProblemDetails
        app.UseStatusCodePages();
        return app;
    }
}
