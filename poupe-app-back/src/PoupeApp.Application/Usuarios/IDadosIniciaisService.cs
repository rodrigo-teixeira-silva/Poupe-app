namespace PoupeApp.Application.Usuarios;

public interface IDadosIniciaisService
{
    // Cria a configuração e as categorias padrão do usuário atual, se ele ainda não tiver.
    // Chamado na primeira requisição autenticada de cada usuário (middleware na Web).
    Task GarantirAsync(CancellationToken cancellationToken = default);
}
