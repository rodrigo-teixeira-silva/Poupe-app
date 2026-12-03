namespace PoupeApp.Domain.Common;

// Entidade que pertence a um usuário: cada usuário só vê e altera os próprios registros.
// O UsuarioId é preenchido automaticamente ao salvar (AppDbContext) com o usuário autenticado.
public interface IPertenceAoUsuario
{
    string UsuarioId { get; set; }
}
