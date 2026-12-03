using Microsoft.AspNetCore.Mvc;
using PoupeApp.Application.Configuracoes;

namespace PoupeApp.Web.Controllers;

[Route("api/configuracao")]
[Tags("Configuração")]
public class ConfiguracaoController(IConfiguracaoService service) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ConfiguracaoDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ConfiguracaoDto>> Obter(CancellationToken cancellationToken) =>
        Ok(await service.ObterAsync(cancellationToken));

    // Mudar a renda base atualiza também o mês atual e os próximos que usavam o valor antigo
    [HttpPut]
    [ProducesResponseType<ConfiguracaoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, Problema)]
    public async Task<ActionResult<ConfiguracaoDto>> Atualizar(AtualizarConfiguracaoRequest request, CancellationToken cancellationToken) =>
        Ok(await service.AtualizarAsync(request, cancellationToken));
}
