namespace PoupeApp.Domain.Entities;

// Lista de categorias (Moradia, Contas, Alimentação, ...) que alimenta as listas suspensas
public class Categoria
{
    public int CategoriaId { get; set; }

    public string Nome { get; set; } = string.Empty;

    public ICollection<Lancamento>? Lancamentos { get; set; } = new HashSet<Lancamento>();
}
