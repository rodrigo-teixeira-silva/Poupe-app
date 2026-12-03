using Microsoft.EntityFrameworkCore;
using Npgsql;
using PoupeApp.Application.Common.Exceptions;
using PoupeApp.Infra.Persistence;

namespace PoupeApp.Tests.Infra;

// Tradução dos erros do PostgreSQL em exceções da Application (que a Web converte em 409/400)
public class ErrosDoBancoTests
{
    private static DbUpdateException ErroDoPostgres(string sqlState) =>
        new("Erro ao salvar", new PostgresException("mensagem do banco", "ERROR", "ERROR", sqlState));

    [Theory]
    [InlineData(PostgresErrorCodes.UniqueViolation, typeof(ConflictException))]
    [InlineData(PostgresErrorCodes.ForeignKeyViolation, typeof(ConflictException))]
    [InlineData(PostgresErrorCodes.CheckViolation, typeof(ValidationException))]
    [InlineData(PostgresErrorCodes.NotNullViolation, typeof(ValidationException))]
    [InlineData(PostgresErrorCodes.StringDataRightTruncation, typeof(ValidationException))]
    public void ErrosConhecidos_ViramExcecoesDaApplication(string sqlState, Type esperado)
    {
        var erro = ErroDoPostgres(sqlState);

        var traduzida = ErrosDoBanco.Traduzir(erro);

        Assert.NotNull(traduzida);
        Assert.IsType(esperado, traduzida);
        Assert.Same(erro, traduzida.InnerException); // a causa original é preservada para o log
    }

    [Fact]
    public void Concorrencia_ViraConflito()
    {
        var traduzida = ErrosDoBanco.Traduzir(new DbUpdateConcurrencyException("concorrência"));

        Assert.IsType<ConflictException>(traduzida);
    }

    [Fact]
    public void ErroDesconhecidoDoBanco_NaoEhTraduzido()
    {
        Assert.Null(ErrosDoBanco.Traduzir(ErroDoPostgres(PostgresErrorCodes.DeadlockDetected)));
    }

    [Fact]
    public void ErroQueNaoVemDoPostgres_NaoEhTraduzido()
    {
        Assert.Null(ErrosDoBanco.Traduzir(new DbUpdateException("outro erro", new InvalidOperationException())));
    }
}
