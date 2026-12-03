using Microsoft.AspNetCore.Mvc;
using PoupeApp.Application.Meses;

namespace PoupeApp.Web.Controllers;

[Route("api/meses")]
[Tags("Meses")]
public class MesesController(IMesReferenciaService service) : ApiControllerBase
{
    // ?ano=2026 filtra por ano (opcional)
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MesReferenciaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MesReferenciaDto>>> Listar([FromQuery] int? ano, CancellationToken cancellationToken) =>
        Ok(await service.ListarAsync(ano, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<MesReferenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<ActionResult<MesReferenciaDto>> Obter(int id, CancellationToken cancellationToken) =>
        Ok(await service.ObterPorIdAsync(id, cancellationToken));

    // Sem rendaBase no corpo, o mês copia a renda base da Configuração
    [HttpPost]
    [ProducesResponseType<MesReferenciaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, Problema)]
    public async Task<ActionResult<MesReferenciaDto>> Criar(CriarMesRequest request, CancellationToken cancellationToken)
    {
        var criado = await service.CriarAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<MesReferenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<ActionResult<MesReferenciaDto>> Atualizar(int id, AtualizarMesRequest request, CancellationToken cancellationToken) =>
        Ok(await service.AtualizarAsync(id, request, cancellationToken));

    // Exclui também os lançamentos do mês
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<IActionResult> Excluir(int id, CancellationToken cancellationToken)
    {
        await service.ExcluirAsync(id, cancellationToken);
        return NoContent();
    }
}
