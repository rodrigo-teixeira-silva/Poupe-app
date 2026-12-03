using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Categorias;

public record CategoriaDto(int Id, string Nome)
{
    public static CategoriaDto De(Categoria c) => new(c.CategoriaId, c.Nome);
}

public record CriarCategoriaRequest(string Nome);
