using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Infra.Persistence.Repositories;

public class ConfiguracaoRepository(AppDbContext context) : IConfiguracaoRepository
{
    // O filtro global já restringe ao usuário atual: há no máximo uma configuração
    public Task<Configuracao?> ObterAsync(CancellationToken cancellationToken = default) =>
        context.Configuracoes.FirstOrDefaultAsync(cancellationToken);

    public void Adicionar(Configuracao configuracao) => context.Configuracoes.Add(configuracao);
}
