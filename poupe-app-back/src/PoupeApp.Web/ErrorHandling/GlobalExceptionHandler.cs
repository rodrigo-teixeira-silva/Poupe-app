using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PoupeApp.Application.Common.Exceptions;

namespace PoupeApp.Web.ErrorHandling;

// Tratamento global de exceções: QUALQUER exceção não tratada na API passa por aqui
// e vira uma resposta ProblemDetails (application/problem+json) padronizada.
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IOptions<ProblemDetailsOptions> problemDetailsOptions,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    // Status não oficial (usado por nginx) para "o cliente desistiu da requisição"
    public const int StatusClienteCancelou = 499;

    public const string MensagemErroInesperado = "Ocorreu um erro inesperado. Tente novamente mais tarde.";

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var request = httpContext.Request;

        // O cliente fechou a conexão: não há para quem responder, e não é erro da API
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Requisição {Metodo} {Caminho} cancelada pelo cliente.", request.Method, request.Path);
            httpContext.Response.StatusCode = StatusClienteCancelou;
            return true;
        }

        var (status, detalhe) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, exception.Message),
            NotFoundException => (StatusCodes.Status404NotFound, exception.Message),
            ConflictException => (StatusCodes.Status409Conflict, exception.Message),
            BadHttpRequestException bad => (bad.StatusCode, "A requisição é inválida ou está malformada."),
            _ => (StatusCodes.Status500InternalServerError, MensagemErroInesperado)
        };

        if (status >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Erro não tratado em {Metodo} {Caminho}.", request.Method, request.Path);
        else
            // Erros esperados (regra de negócio): sem stack trace, mas com a causa original, se houver (ex.: erro do banco)
            logger.LogWarning(exception.InnerException, "{Status} em {Metodo} {Caminho}: {Mensagem}",
                status, request.Method, request.Path, exception.Message);

        var problem = new ProblemDetails { Status = status, Detail = detalhe };

        // Detalhes técnicos só em desenvolvimento: em produção não vazamos mensagens internas
        if (status >= StatusCodes.Status500InternalServerError && environment.IsDevelopment())
        {
            problem.Extensions["exception"] = new
            {
                type = exception.GetType().FullName,
                message = exception.Message,
                stackTrace = exception.StackTrace
            };
        }

        httpContext.Response.StatusCode = status;

        var contexto = new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem
        };

        if (!await problemDetailsService.TryWriteAsync(contexto))
        {
            // O cliente pediu outro formato (ex.: Accept: text/html) e o ASP.NET não escreveu nada.
            // Responde em JSON mesmo assim, com o mesmo traceId/título/instance das demais respostas.
            problem.Extensions.TryAdd("traceId", Activity.Current?.Id ?? httpContext.TraceIdentifier);
            problemDetailsOptions.Value.CustomizeProblemDetails?.Invoke(contexto);
            await httpContext.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null,
                "application/problem+json", cancellationToken);
        }

        return true;
    }
}
