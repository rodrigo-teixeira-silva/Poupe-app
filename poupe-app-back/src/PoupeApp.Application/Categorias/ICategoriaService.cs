namespace PoupeApp.Application.Categorias;

public interface ICategoriaService
{
    Task<IReadOnlyList<CategoriaDto>> ListarAsync(CancellationToken cancellationToken = default);
    Task<CategoriaDto> ObterPorIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CategoriaDto> CriarAsync(CriarCategoriaRequest request, CancellationToken cancellationToken = default);
}
