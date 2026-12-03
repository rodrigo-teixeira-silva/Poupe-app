using System.Security.Claims;
using PoupeApp.Application.Common.Interfaces;

namespace PoupeApp.Web.Autenticacao;

// Usuário da requisição atual, lido do token (claim NameIdentifier = Id do usuário no Identity)
public class UsuarioAtual(IHttpContextAccessor httpContextAccessor) : IUsuarioAtual
{
    public string? Id => httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
}
