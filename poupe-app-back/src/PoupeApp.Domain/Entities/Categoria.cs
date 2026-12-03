using PoupeApp.Domain.Common;

namespace PoupeApp.Domain.Entities;

// Lista de categorias (Moradia, Contas, Alimentação, ...) que alimenta as listas suspensas
public class Categoria : IPertenceAoUsuario
{
    public int CategoriaId { get; set; }

    // Dono do registro (preenchido automaticamente ao salvar)
    public string UsuarioId { get; set; } = string.Empty;

    public string Nome { get; set; } = string.Empty;

    public ICollection<Lancamento>? Lancamentos { get; set; } = new HashSet<Lancamento>();
}
