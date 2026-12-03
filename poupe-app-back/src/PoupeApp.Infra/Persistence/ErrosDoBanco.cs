using Microsoft.EntityFrameworkCore;
using Npgsql;
using PoupeApp.Application.Common.Exceptions;

namespace PoupeApp.Infra.Persistence;

// Traduz erros do PostgreSQL em exceções da Application, para que a camada Web
// responda 409/400 em vez de 500 sem precisar conhecer o banco.
public static class ErrosDoBanco
{
    // Devolve a exceção traduzida, ou null se o erro não for conhecido (vira 500)
    public static Exception? Traduzir(DbUpdateException ex) => ex switch
    {
        DbUpdateConcurrencyException => new ConflictException(
            "O registro foi alterado ou removido por outra operação. Recarregue os dados e tente novamente.", ex),

        { InnerException: PostgresException pg } => pg.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => new ConflictException(
                "Já existe um registro com esses dados.", ex),
            PostgresErrorCodes.ForeignKeyViolation => new ConflictException(
                "O registro está vinculado a outros dados e não pode ser alterado ou removido.", ex),
            PostgresErrorCodes.CheckViolation => new ValidationException(
                "Um dos valores está fora do intervalo permitido.", ex),
            PostgresErrorCodes.NotNullViolation => new ValidationException(
                "Um campo obrigatório não foi preenchido.", ex),
            PostgresErrorCodes.StringDataRightTruncation => new ValidationException(
                "Um dos textos é maior do que o permitido.", ex),
            _ => null
        },

        _ => null
    };
}
