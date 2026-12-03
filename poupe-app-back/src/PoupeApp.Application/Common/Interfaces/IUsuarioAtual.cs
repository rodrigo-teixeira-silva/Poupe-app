namespace PoupeApp.Application.Common.Interfaces;

// Usuário autenticado na requisição atual. Implementado na camada Web (a partir do token).
// Id nulo = requisição anônima: nenhum dado de usuário é visível.
public interface IUsuarioAtual
{
    string? Id { get; }
}
