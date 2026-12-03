namespace PoupeApp.Application.Categorias;

public interface ICategoriaService
{
    Task<IReadOnlyList<CategoriaDto>> ListarAsync(CancellationToken cancellationToken = default);
    Task<CategoriaDto> ObterPorIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CategoriaDto> CriarAsync(SalvarCategoriaRequest request, CancellationToken cancellationToken = default);
    Task<CategoriaDto> AtualizarAsync(int id, SalvarCategoriaRequest request, CancellationToken cancellationToken = default);
    Task ExcluirAsync(int id, CancellationToken cancellationToken = default);
}
