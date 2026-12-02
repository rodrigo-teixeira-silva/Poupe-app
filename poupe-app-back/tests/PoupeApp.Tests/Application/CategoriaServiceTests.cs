using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Categorias;
using PoupeApp.Application.Common.Exceptions;
using PoupeApp.Infra.Persistence;
using PoupeApp.Infra.Persistence.Repositories;

namespace PoupeApp.Tests.Application;

// Testa o caso de uso com o repositório real sobre um banco em memória (já com os seeds)
public class CategoriaServiceTests : IDisposable
{
    private readonly AppDbContext _ctx;
    private readonly CategoriaService _service;

    // Token do xUnit v3: permite cancelar o teste (regra xUnit1051)
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public CategoriaServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _ctx = new AppDbContext(options);
        _ctx.Database.EnsureCreated();
        _service = new CategoriaService(new CategoriaRepository(_ctx), _ctx);
    }

    public void Dispose() => _ctx.Dispose();

    [Fact]
    public async Task Listar_RetornaSeedsOrdenadosPorNome()
    {
        var lista = await _service.ListarAsync(Ct);

        Assert.Equal(10, lista.Count);
        Assert.Equal(lista.Select(c => c.Nome).Order(), lista.Select(c => c.Nome));
    }

    [Fact]
    public async Task ObterPorId_Existente()
    {
        var c = await _service.ObterPorIdAsync(1, Ct);

        Assert.Equal(new CategoriaDto(1, "Moradia"), c);
    }

    [Fact]
    public async Task ObterPorId_Inexistente_LancaNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.ObterPorIdAsync(999, Ct));
    }

    [Fact]
    public async Task Criar_SalvaComNomeSemEspacos()
    {
        var criada = await _service.CriarAsync(new CriarCategoriaRequest("  Lazer  "), Ct);

        Assert.Equal("Lazer", criada.Nome);
        Assert.True(criada.Id > 0);
        Assert.Equal(11, await _ctx.Categorias.CountAsync(Ct));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Criar_NomeVazio_LancaValidation(string nome)
    {
        await Assert.ThrowsAsync<ValidationException>(() => _service.CriarAsync(new CriarCategoriaRequest(nome), Ct));
    }

    [Fact]
    public async Task Criar_NomeMuitoLongo_LancaValidation()
    {
        var nome = new string('a', CategoriaService.TamanhoMaximoNome + 1);

        await Assert.ThrowsAsync<ValidationException>(() => _service.CriarAsync(new CriarCategoriaRequest(nome), Ct));
    }

    [Fact]
    public async Task Criar_NomeDuplicadoIgnorandoMaiusculas_LancaConflict()
    {
        await Assert.ThrowsAsync<ConflictException>(() => _service.CriarAsync(new CriarCategoriaRequest("moradia"), Ct));
    }
}
