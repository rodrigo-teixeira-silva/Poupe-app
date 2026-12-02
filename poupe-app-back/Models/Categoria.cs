using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PoupeApp.Models;

// Lista de categorias (Moradia, Contas, Alimentação, ...) que alimenta as listas suspensas
[Table("Categorias")]
public class Categoria
{
    public Categoria()
    {
        Lancamentos = new HashSet<Lancamento>();
    }

    [Key]
    public int CategoriaId { get; set; }

    [Required]
    [StringLength(100)]
    public string Nome { get; set; } = string.Empty;

    public ICollection<Lancamento>? Lancamentos { get; set; }
}
