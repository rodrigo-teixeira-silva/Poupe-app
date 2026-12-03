using PoupeApp.Application.Common;
using PoupeApp.Application.Common.Exceptions;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Meses;

public class MesReferenciaService(
    IMesReferenciaRepository repository,
    IConfiguracaoRepository configuracoes,
    IUnitOfWork unitOfWork) : IMesReferenciaService
{
    public async Task<IReadOnlyList<MesReferenciaDto>> ListarAsync(int? ano = null, CancellationToken cancellationToken = default) =>
        (await repository.ListarAsync(ano, cancellationToken)).Select(MesReferenciaDto.De).ToList();

    public async Task<MesReferenciaDto> ObterPorIdAsync(int id, CancellationToken cancellationToken = default) =>
        MesReferenciaDto.De(await repository.ObterComLancamentosAsync(id, cancellationToken) ?? throw NaoEncontrado(id));

    public async Task<MesReferenciaDto> CriarAsync(CriarMesRequest request, CancellationToken cancellationToken = default)
    {
        Validar.Intervalo(request.Ano, 2000, 2100, "Ano");
        Validar.Intervalo(request.Mes, 1, 12, "Mês");
        if (request.RendaBase is decimal rendaInformada)
            Validar.NaoNegativo(rendaInformada, "Renda base");
        Validar.NaoNegativo(request.RendaExtra, "Renda extra");
        Validar.NaoNegativo(request.ValoresAParte, "Valores à parte");

        if (await repository.ExisteAsync(request.Ano, request.Mes, cancellationToken: cancellationToken))
            throw new ConflictException($"O mês {request.Mes:00}/{request.Ano} já existe.");

        // Sem RendaBase no request: copia a da Configuração (o mês guarda a sua, para não mudar o histórico)
        var rendaBase = request.RendaBase
            ?? (await configuracoes.ObterAsync(cancellationToken))?.RendaMensalBase
            ?? throw new NotFoundException("Configuração não encontrada. Aplique as migrations do banco.");

        var mes = new MesReferencia
        {
            Ano = request.Ano,
            Mes = request.Mes,
            RendaBase = rendaBase,
            RendaExtra = request.RendaExtra,
            ValoresAParte = request.ValoresAParte
        };
        repository.Adicionar(mes);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await ObterPorIdAsync(mes.MesReferenciaId, cancellationToken);
    }

    public async Task<MesReferenciaDto> AtualizarAsync(int id, AtualizarMesRequest request, CancellationToken cancellationToken = default)
    {
        Validar.NaoNegativo(request.RendaBase, "Renda base");
        Validar.NaoNegativo(request.RendaExtra, "Renda extra");
        Validar.NaoNegativo(request.ValoresAParte, "Valores à parte");

        var mes = await repository.ObterPorIdAsync(id, cancellationToken) ?? throw NaoEncontrado(id);
        mes.RendaBase = request.RendaBase;
        mes.RendaExtra = request.RendaExtra;
        mes.ValoresAParte = request.ValoresAParte;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await ObterPorIdAsync(id, cancellationToken);
    }

    public async Task ExcluirAsync(int id, CancellationToken cancellationToken = default)
    {
        var mes = await repository.ObterPorIdAsync(id, cancellationToken) ?? throw NaoEncontrado(id);
        repository.Remover(mes);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static NotFoundException NaoEncontrado(int id) => new($"Mês de referência {id} não encontrado.");
}
