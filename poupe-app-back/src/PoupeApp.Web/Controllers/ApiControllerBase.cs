using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PoupeApp.Web.Controllers;

// Base de todos os controllers da API: o que é comum fica aqui (os atributos são herdados).
// - [ApiController]: validação automática do corpo e respostas 400 em ProblemDetails
// - [Authorize]: todos os endpoints exigem login (token); cada usuário só vê os próprios dados
// - 401 e 500 documentados no Swagger para todos os endpoints
// Erros de negócio não são tratados nos controllers: os serviços lançam exceções e o
// tratamento global (ErrorHandling) responde em ProblemDetails.
[ApiController]
[Authorize]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, Problema)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, Problema)]
public abstract class ApiControllerBase : ControllerBase
{
    // Content-Type das respostas de erro (RFC 9457)
    public const string Problema = "application/problem+json";
}
