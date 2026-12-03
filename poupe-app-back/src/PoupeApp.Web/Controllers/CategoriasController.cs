using Microsoft.AspNetCore.Mvc;
using PoupeApp.Application.Categorias;

namespace PoupeApp.Web.Controllers;

[Route("api/categorias")]
[Tags("Categorias")]
public class CategoriasController(ICategoriaService service) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CategoriaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoriaDto>>> Listar(CancellationToken cancellationToken) =>
        Ok(await service.ListarAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<CategoriaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<ActionResult<CategoriaDto>> Obter(int id, CancellationToken cancellationToken) =>
        Ok(await service.ObterPorIdAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType<CategoriaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, Problema)]
    public async Task<ActionResult<CategoriaDto>> Criar(SalvarCategoriaRequest request, CancellationToken cancellationToken)
    {
        var criada = await service.CriarAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obter), new { id = criada.Id }, criada);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<CategoriaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, Problema)]
    public async Task<ActionResult<CategoriaDto>> Atualizar(int id, SalvarCategoriaRequest request, CancellationToken cancellationToken) =>
        Ok(await service.AtualizarAsync(id, request, cancellationToken));

    // 409 se a categoria tiver lançamentos
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, Problema)]
    public async Task<IActionResult> Excluir(int id, CancellationToken cancellationToken)
    {
        await service.ExcluirAsync(id, cancellationToken);
        return NoContent();
    }
}
