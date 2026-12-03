using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Categorias;

public record CategoriaDto(int Id, string Nome)
{
    public static CategoriaDto De(Categoria c) => new(c.CategoriaId, c.Nome);
}

// Usado para criar (POST) e para atualizar (PUT)
public record SalvarCategoriaRequest(string Nome);
