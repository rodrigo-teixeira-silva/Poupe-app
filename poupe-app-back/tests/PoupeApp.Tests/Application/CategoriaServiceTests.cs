using PoupeApp.Application.Categorias;
using PoupeApp.Application.Common.Exceptions;
using PoupeApp.Domain.Entities;
using PoupeApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using PoupeApp.Infra.Persistence;
using PoupeApp.Infra.Persistence.Repositories;
using PoupeApp.Tests.Apoio;

namespace PoupeApp.Tests.Application;

// Testa o caso de uso com o repositório real sobre um banco em memória (já com os seeds)
public class CategoriaServiceTests : IDisposable
{
    private readonly AppDbContext _ctx;
    private readonly CategoriaService _service;

    public CategoriaServiceTests()
    {
        _ctx = BancoEmMemoria.Criar();
        BancoEmMemoria.CriarDadosIniciais(_ctx); // 10 categorias padrão do usuário
        _service = new CategoriaService(new CategoriaRepository(_ctx), _ctx);
    }

    public void Dispose() => _ctx.Dispose();

    // Token do xUnit v3: permite cancelar o teste (regra xUnit1051)
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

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
        Assert.Equal(new CategoriaDto(1, "Moradia"), await _service.ObterPorIdAsync(1, Ct));
    }

    [Fact]
    public async Task ObterPorId_Inexistente_LancaNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.ObterPorIdAsync(999, Ct));
    }

    [Fact]
    public async Task Criar_SalvaComNomeSemEspacos()
    {
        var criada = await _service.CriarAsync(new SalvarCategoriaRequest("  Lazer  "), Ct);

        Assert.Equal("Lazer", criada.Nome);
        Assert.True(criada.Id > 0);
        Assert.Equal(11, await _ctx.Categorias.CountAsync(Ct));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Criar_NomeVazio_LancaValidation(string nome)
    {
        await Assert.ThrowsAsync<ValidationException>(() => _service.CriarAsync(new SalvarCategoriaRequest(nome), Ct));
    }

    [Fact]
    public async Task Criar_NomeMuitoLongo_LancaValidation()
    {
        var nome = new string('a', CategoriaService.TamanhoMaximoNome + 1);

        await Assert.ThrowsAsync<ValidationException>(() => _service.CriarAsync(new SalvarCategoriaRequest(nome), Ct));
    }

    [Fact]
    public async Task Criar_NomeDuplicadoIgnorandoMaiusculas_LancaConflict()
    {
        await Assert.ThrowsAsync<ConflictException>(() => _service.CriarAsync(new SalvarCategoriaRequest("moradia"), Ct));
    }

    [Fact]
    public async Task Atualizar_TrocaONome()
    {
        var atualizada = await _service.AtualizarAsync(10, new SalvarCategoriaRequest("Diversos"), Ct);

        Assert.Equal(new CategoriaDto(10, "Diversos"), atualizada);
        Assert.Equal("Diversos", (await _ctx.Categorias.FindAsync([10], Ct))!.Nome);
    }

    [Fact]
    public async Task Atualizar_ComOProprioNome_NaoEhConflito()
    {
        Assert.Equal("Moradia", (await _service.AtualizarAsync(1, new SalvarCategoriaRequest("Moradia"), Ct)).Nome);
    }

    [Fact]
    public async Task Atualizar_ComNomeDeOutraCategoria_LancaConflict()
    {
        await Assert.ThrowsAsync<ConflictException>(() => _service.AtualizarAsync(1, new SalvarCategoriaRequest("Contas"), Ct));
    }

    [Fact]
    public async Task Excluir_SemLancamentos_Remove()
    {
        await _service.ExcluirAsync(10, Ct);

        Assert.Null(await _ctx.Categorias.FindAsync([10], Ct));
    }

    [Fact]
    public async Task Excluir_ComLancamentos_LancaConflict()
    {
        _ctx.Lancamentos.Add(new Lancamento
        {
            Descricao = "Aluguel",
            Valor = 1500m,
            Status = StatusLancamento.Pago,
            CategoriaId = 1,
            MesReferencia = new MesReferencia { Ano = 2026, Mes = 1 }
        });
        await _ctx.SaveChangesAsync(Ct);

        await Assert.ThrowsAsync<ConflictException>(() => _service.ExcluirAsync(1, Ct));
    }
}
