using Microsoft.AspNetCore.Identity;

namespace PoupeApp.Web.Autenticacao;

// Mensagens de erro do cadastro (Identity) em português
public class IdentityErrosPtBr : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => Erro(nameof(DefaultError), "Ocorreu um erro desconhecido.");
    public override IdentityError DuplicateEmail(string email) => Erro(nameof(DuplicateEmail), $"O e-mail '{email}' já está cadastrado.");
    public override IdentityError DuplicateUserName(string userName) => Erro(nameof(DuplicateUserName), $"O e-mail '{userName}' já está cadastrado.");
    public override IdentityError InvalidEmail(string? email) => Erro(nameof(InvalidEmail), $"O e-mail '{email}' é inválido.");
    public override IdentityError InvalidUserName(string? userName) => Erro(nameof(InvalidUserName), $"O e-mail '{userName}' é inválido.");
    public override IdentityError PasswordTooShort(int length) => Erro(nameof(PasswordTooShort), $"A senha deve ter pelo menos {length} caracteres.");
    public override IdentityError PasswordRequiresDigit() => Erro(nameof(PasswordRequiresDigit), "A senha deve ter pelo menos um número.");
    public override IdentityError PasswordRequiresLower() => Erro(nameof(PasswordRequiresLower), "A senha deve ter pelo menos uma letra minúscula.");
    public override IdentityError PasswordRequiresUpper() => Erro(nameof(PasswordRequiresUpper), "A senha deve ter pelo menos uma letra maiúscula.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Erro(nameof(PasswordRequiresNonAlphanumeric), "A senha deve ter pelo menos um caractere especial.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Erro(nameof(PasswordRequiresUniqueChars), $"A senha deve ter pelo menos {uniqueChars} caracteres diferentes.");
    public override IdentityError PasswordMismatch() => Erro(nameof(PasswordMismatch), "Senha incorreta.");

    private static IdentityError Erro(string code, string description) => new() { Code = code, Description = description };
}
