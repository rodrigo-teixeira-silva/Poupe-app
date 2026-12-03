using Microsoft.AspNetCore.Identity;

namespace PoupeApp.Infra.Identity;

// Usuário do app (ASP.NET Core Identity). Login pelo e-mail.
// Fica na Infra: o Domain só conhece o UsuarioId (texto), sem depender do Identity.
public class Usuario : IdentityUser
{
}
