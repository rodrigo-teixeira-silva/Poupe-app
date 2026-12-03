using Microsoft.EntityFrameworkCore;
using PoupeApp.Infra.Persistence;
using PoupeApp.Tests.Apoio;

namespace PoupeApp.Tests.Infra;

// Valida o modelo com o provider real (Npgsql) sem precisar de um banco rodando:
// GenerateCreateScript só monta o SQL, não abre conexão.
public class PostgresModelTests
{
    private static string GerarScript()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=fake;Username=fake;Password=fake")
            .Options;
        using var ctx = new AppDbContext(options, new UsuarioFixo(null));
        return ctx.Database.GenerateCreateScript();
    }

    [Theory]
    [InlineData("CREATE TABLE \"Categorias\"")]
    [InlineData("CREATE TABLE \"Configuracoes\"")]
    [InlineData("CREATE TABLE \"MesesReferencia\"")]
    [InlineData("CREATE TABLE \"Parcelamentos\"")]
    [InlineData("CREATE TABLE \"Lancamentos\"")]
    [InlineData("\"Valor\" numeric(18,2)")]
    [InlineData("\"PercentualAlerta\" numeric(5,4)")]
    [InlineData("\"PrimeiraParcela\" date")]
    [InlineData("\"Status\" character varying(20)")]
    [InlineData("CONSTRAINT \"CK_MesesReferencia_Mes\" CHECK (\"Mes\" BETWEEN 1 AND 12)")]
    [InlineData("CREATE UNIQUE INDEX \"IX_MesesReferencia_UsuarioId_Ano_Mes\"")]
    [InlineData("CREATE UNIQUE INDEX \"IX_Categorias_UsuarioId_Nome\"")]
    [InlineData("CREATE UNIQUE INDEX \"IX_Configuracoes_UsuarioId\"")]
    [InlineData("CREATE TABLE \"AspNetUsers\"")]
    [InlineData("CONSTRAINT \"FK_Lancamentos_AspNetUsers_UsuarioId\" FOREIGN KEY (\"UsuarioId\") REFERENCES \"AspNetUsers\" (\"Id\") ON DELETE CASCADE")]
    public void ScriptDeCriacao_ContemEstruturaEsperada(string trecho)
    {
        Assert.Contains(trecho, GerarScript());
    }

    [Theory]
    [InlineData("TotalGastos")]
    [InlineData("Positivo")]
    [InlineData("ParcelaTexto")]
    [InlineData("SaldoRestante")]
    public void PropriedadesCalculadas_NaoViramColunas(string coluna)
    {
        Assert.DoesNotContain($"\"{coluna}\"", GerarScript());
    }
}
