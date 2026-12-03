using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Common.Interfaces;

public interface IConfiguracaoRepository
{
    // Configuração do usuário atual (uma por usuário). Volta rastreada para poder ser alterada
    Task<Configuracao?> ObterAsync(CancellationToken cancellationToken = default);
    void Adicionar(Configuracao configuracao);
}
