using PoupeApp.Application.Common;
using PoupeApp.Application.Common.Exceptions;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Categorias;

public class CategoriaService(ICategoriaRepository repository, IUnitOfWork unitOfWork) : ICategoriaService
{
    public const int TamanhoMaximoNome = 100;

    public async Task<IReadOnlyList<CategoriaDto>> ListarAsync(CancellationToken cancellationToken = default) =>
        (await repository.ListarAsync(cancellationToken)).Select(CategoriaDto.De).ToList();

    public async Task<CategoriaDto> ObterPorIdAsync(int id, CancellationToken cancellationToken = default) =>
        CategoriaDto.De(await ObterAsync(id, cancellationToken));

    public async Task<CategoriaDto> CriarAsync(SalvarCategoriaRequest request, CancellationToken cancellationToken = default)
    {
        var nome = await ValidarNomeAsync(request.Nome, ignorarId: null, cancellationToken);

        var categoria = new Categoria { Nome = nome };
        repository.Adicionar(categoria);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CategoriaDto.De(categoria);
    }

    public async Task<CategoriaDto> AtualizarAsync(int id, SalvarCategoriaRequest request, CancellationToken cancellationToken = default)
    {
        var categoria = await ObterAsync(id, cancellationToken);
        categoria.Nome = await ValidarNomeAsync(request.Nome, ignorarId: id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CategoriaDto.De(categoria);
    }

    public async Task ExcluirAsync(int id, CancellationToken cancellationToken = default)
    {
        var categoria = await ObterAsync(id, cancellationToken);
        if (await repository.EmUsoAsync(id, cancellationToken))
            throw new ConflictException($"A categoria \"{categoria.Nome}\" tem lançamentos e não pode ser excluída.");

        repository.Remover(categoria);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Categoria> ObterAsync(int id, CancellationToken cancellationToken) =>
        await repository.ObterPorIdAsync(id, cancellationToken)
        ?? throw new NotFoundException($"Categoria {id} não encontrada.");

    private async Task<string> ValidarNomeAsync(string? nome, int? ignorarId, CancellationToken cancellationToken)
    {
        var texto = Validar.Texto(nome, "Nome", TamanhoMaximoNome);
        if (await repository.ExisteComNomeAsync(texto, ignorarId, cancellationToken))
            throw new ConflictException($"Já existe uma categoria chamada \"{texto}\".");
        return texto;
    }
}
