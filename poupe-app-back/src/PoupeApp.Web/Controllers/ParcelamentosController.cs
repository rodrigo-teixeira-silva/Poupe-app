using Microsoft.AspNetCore.Mvc;
using PoupeApp.Application.Parcelamentos;

namespace PoupeApp.Web.Controllers;

[Route("api/parcelamentos")]
[Tags("Parcelamentos")]
public class ParcelamentosController(IParcelamentoService service) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ParcelamentoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ParcelamentoDto>>> Listar(CancellationToken cancellationToken) =>
        Ok(await service.ListarAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<ParcelamentoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<ActionResult<ParcelamentoDto>> Obter(int id, CancellationToken cancellationToken) =>
        Ok(await service.ObterPorIdAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType<ParcelamentoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    public async Task<ActionResult<ParcelamentoDto>> Criar(SalvarParcelamentoRequest request, CancellationToken cancellationToken)
    {
        var criado = await service.CriarAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<ParcelamentoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<ActionResult<ParcelamentoDto>> Atualizar(int id, SalvarParcelamentoRequest request, CancellationToken cancellationToken) =>
        Ok(await service.AtualizarAsync(id, request, cancellationToken));

    // Cria um lançamento (Pendente) para cada parcela no mês em que ela cai, criando os meses que faltarem.
    // Parcelas que já têm lançamento são puladas: pode ser chamado de novo sem duplicar.
    // Sem categoriaId no corpo, usa a categoria "Parcelamentos".
    [HttpPost("{id:int}/lancamentos")]
    [ProducesResponseType<GerarLancamentosResultado>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<ActionResult<GerarLancamentosResultado>> GerarLancamentos(int id, GerarLancamentosRequest? request, CancellationToken cancellationToken) =>
        Ok(await service.GerarLancamentosAsync(id, request ?? new GerarLancamentosRequest(), cancellationToken));

    // Os lançamentos ligados ao parcelamento ficam, só perdem o vínculo
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<IActionResult> Excluir(int id, CancellationToken cancellationToken)
    {
        await service.ExcluirAsync(id, cancellationToken);
        return NoContent();
    }
}
