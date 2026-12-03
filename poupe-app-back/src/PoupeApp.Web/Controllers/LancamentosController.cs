using Microsoft.AspNetCore.Mvc;
using PoupeApp.Application.Lancamentos;
using PoupeApp.Domain.Enums;

namespace PoupeApp.Web.Controllers;

[Route("api/lancamentos")]
[Tags("Lançamentos")]
public class LancamentosController(ILancamentoService service) : ApiControllerBase
{
    // Lista com filtros opcionais: ?ano=2026&categoriaId=1&status=Pendente
    // Paginação opcional: &pagina=1&tamanhoPagina=50 (sem "pagina", devolve tudo).
    // O total de itens que atendem ao filtro vai no cabeçalho X-Total-Count.
    // O app usa ?ano=2026 para carregar o ano inteiro numa chamada.
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<LancamentoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    public async Task<ActionResult<IReadOnlyList<LancamentoDto>>> Listar(
        [FromQuery] int? ano,
        [FromQuery] int? categoriaId,
        [FromQuery] StatusLancamento? status,
        [FromQuery] int? pagina,
        [FromQuery] int? tamanhoPagina,
        CancellationToken cancellationToken)
    {
        var resultado = await service.ListarAsync(new FiltroLancamentos(ano, categoriaId, status, pagina, tamanhoPagina), cancellationToken);
        Response.Headers[CabecalhoTotal] = resultado.Total.ToString();
        return Ok(resultado.Itens);
    }

    public const string CabecalhoTotal = "X-Total-Count";

    // Rota aninhada no mês ("~/" ignora o prefixo do controller)
    [HttpGet("~/api/meses/{mesId:int}/lancamentos")]
    [ProducesResponseType<IReadOnlyList<LancamentoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<ActionResult<IReadOnlyList<LancamentoDto>>> ListarDoMes(int mesId, CancellationToken cancellationToken) =>
        Ok(await service.ListarPorMesAsync(mesId, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<LancamentoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<ActionResult<LancamentoDto>> Obter(int id, CancellationToken cancellationToken) =>
        Ok(await service.ObterPorIdAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType<LancamentoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    public async Task<ActionResult<LancamentoDto>> Criar(SalvarLancamentoRequest request, CancellationToken cancellationToken)
    {
        var criado = await service.CriarAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<LancamentoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<ActionResult<LancamentoDto>> Atualizar(int id, SalvarLancamentoRequest request, CancellationToken cancellationToken) =>
        Ok(await service.AtualizarAsync(id, request, cancellationToken));

    // Só o status (Pago/Pendente), sem reenviar o lançamento inteiro
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<LancamentoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<ActionResult<LancamentoDto>> AlterarStatus(int id, AlterarStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await service.AlterarStatusAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]
    public async Task<IActionResult> Excluir(int id, CancellationToken cancellationToken)
    {
        await service.ExcluirAsync(id, cancellationToken);
        return NoContent();
    }
}
