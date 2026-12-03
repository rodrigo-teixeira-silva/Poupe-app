using PoupeApp.Application.Common.Exceptions;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Categorias;

// Caso de uso de exemplo: use como modelo para Lançamentos, Meses, Parcelamentos e Configuração.
public class CategoriaService(ICategoriaRepository repository, IUnitOfWork unitOfWork) : ICategoriaService
{
    public const int TamanhoMaximoNome = 100;

    public async Task<IReadOnlyList<CategoriaDto>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var categorias = await repository.ListarAsync(cancellationToken);
        return categorias.Select(CategoriaDto.De).ToList();
    }

    public async Task<CategoriaDto> ObterPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var categoria = await repository.ObterPorIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Categoria {id} não encontrada.");
        return CategoriaDto.De(categoria);
    }

    public async Task<CategoriaDto> CriarAsync(CriarCategoriaRequest request, CancellationToken cancellationToken = default)
    {
        var nome = request.Nome?.Trim() ?? string.Empty;

        if (nome.Length == 0)
            throw new ValidationException("O nome da categoria é obrigatório.");
        if (nome.Length > TamanhoMaximoNome)
            throw new ValidationException($"O nome da categoria deve ter no máximo {TamanhoMaximoNome} caracteres.");
        if (await repository.ExisteComNomeAsync(nome, cancellationToken))
            throw new ConflictException($"Já existe uma categoria chamada \"{nome}\".");

        var categoria = new Categoria { Nome = nome };
        repository.Adicionar(categoria);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CategoriaDto.De(categoria);
    }
}
