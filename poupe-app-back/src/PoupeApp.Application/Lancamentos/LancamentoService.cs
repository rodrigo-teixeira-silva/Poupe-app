using PoupeApp.Application.Common;
using PoupeApp.Application.Common.Exceptions;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Application.Common.Paginacao;
using PoupeApp.Domain.Entities;
using PoupeApp.Domain.Enums;

namespace PoupeApp.Application.Lancamentos;

public class LancamentoService(
    ILancamentoRepository repository,
    IMesReferenciaRepository meses,
    ICategoriaRepository categorias,
    IParcelamentoRepository parcelamentos,
    IUnitOfWork unitOfWork) : ILancamentoService
{
    public const int TamanhoMaximoDescricao = 150;

    public async Task<Pagina<LancamentoDto>> ListarAsync(FiltroLancamentos filtro, CancellationToken cancellationToken = default)
    {
        if (filtro.Ano is int ano)
            Validar.Intervalo(ano, 2000, 2100, "Ano");
        if (filtro.Status is StatusLancamento status)
            ValidarStatus(status);
        if (filtro.Pagina is int numeroPagina)
            Validar.Intervalo(numeroPagina, 1, int.MaxValue, "Página");
        if (filtro.TamanhoPagina is int tamanho)
            Validar.Intervalo(tamanho, 1, FiltroLancamentos.TamanhoPaginaMaximo, "Tamanho da página");

        var pagina = await repository.ListarAsync(filtro, cancellationToken);
        return new Pagina<LancamentoDto>(pagina.Itens.Select(LancamentoDto.De).ToList(), pagina.Total);
    }

    public async Task<IReadOnlyList<LancamentoDto>> ListarPorMesAsync(int mesReferenciaId, CancellationToken cancellationToken = default)
    {
        if (!await meses.ExisteAsync(mesReferenciaId, cancellationToken))
            throw new NotFoundException($"Mês de referência {mesReferenciaId} não encontrado.");

        return (await repository.ListarPorMesAsync(mesReferenciaId, cancellationToken)).Select(LancamentoDto.De).ToList();
    }

    public async Task<LancamentoDto> ObterPorIdAsync(int id, CancellationToken cancellationToken = default) =>
        LancamentoDto.De(await repository.ObterCompletoAsync(id, cancellationToken) ?? throw NaoEncontrado(id));

    public async Task<LancamentoDto> CriarAsync(SalvarLancamentoRequest request, CancellationToken cancellationToken = default)
    {
        var lancamento = new Lancamento();
        await AplicarAsync(lancamento, request, cancellationToken);
        repository.Adicionar(lancamento);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await ObterPorIdAsync(lancamento.LancamentoId, cancellationToken);
    }

    public async Task<LancamentoDto> AtualizarAsync(int id, SalvarLancamentoRequest request, CancellationToken cancellationToken = default)
    {
        var lancamento = await repository.ObterPorIdAsync(id, cancellationToken) ?? throw NaoEncontrado(id);
        await AplicarAsync(lancamento, request, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await ObterPorIdAsync(id, cancellationToken);
    }

    public async Task<LancamentoDto> AlterarStatusAsync(int id, AlterarStatusRequest request, CancellationToken cancellationToken = default)
    {
        ValidarStatus(request.Status);

        var lancamento = await repository.ObterPorIdAsync(id, cancellationToken) ?? throw NaoEncontrado(id);
        lancamento.Status = request.Status;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await ObterPorIdAsync(id, cancellationToken);
    }

    public async Task ExcluirAsync(int id, CancellationToken cancellationToken = default)
    {
        var lancamento = await repository.ObterPorIdAsync(id, cancellationToken) ?? throw NaoEncontrado(id);
        repository.Remover(lancamento);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // Valida o request e copia os valores para a entidade (usado no criar e no atualizar)
    private async Task AplicarAsync(Lancamento lancamento, SalvarLancamentoRequest request, CancellationToken cancellationToken)
    {
        var descricao = Validar.Texto(request.Descricao, "Descrição", TamanhoMaximoDescricao);
        Validar.NaoNegativo(request.Valor, "Valor");
        if (request.ValorAlternativo is decimal alternativo)
            Validar.NaoNegativo(alternativo, "Valor alternativo");
        ValidarStatus(request.Status);

        if (!await meses.ExisteAsync(request.MesReferenciaId, cancellationToken))
            throw new ValidationException($"O mês de referência {request.MesReferenciaId} não existe.");
        if (!await categorias.ExisteAsync(request.CategoriaId, cancellationToken))
            throw new ValidationException($"A categoria {request.CategoriaId} não existe.");

        if (request.ParcelamentoId is int parcelamentoId)
        {
            var parcelamento = await parcelamentos.ObterPorIdAsync(parcelamentoId, cancellationToken)
                ?? throw new ValidationException($"O parcelamento {parcelamentoId} não existe.");
            if (request.NumeroParcela is int numero)
                await ValidarParcelaAsync(parcelamento, numero, request.MesReferenciaId, lancamento.LancamentoId, cancellationToken);
        }
        else if (request.NumeroParcela is int numeroSemParcelamento)
        {
            Validar.Intervalo(numeroSemParcelamento, 1, 600, "Número da parcela");
        }

        lancamento.Descricao = descricao;
        lancamento.Valor = request.Valor;
        lancamento.ValorAlternativo = request.ValorAlternativo;
        lancamento.Status = request.Status;
        lancamento.MesReferenciaId = request.MesReferenciaId;
        lancamento.CategoriaId = request.CategoriaId;
        lancamento.ParcelamentoId = request.ParcelamentoId;
        lancamento.NumeroParcela = request.NumeroParcela;
    }

    // Regras da parcela ligada a um parcelamento:
    // - o número precisa existir no parcelamento (1..NumeroParcelas);
    // - a mesma parcela não pode ter dois lançamentos (409);
    // - a parcela N precisa estar no mês em que ela cai (primeira parcela + N - 1 meses).
    private async Task ValidarParcelaAsync(Parcelamento parcelamento, int numero, int mesReferenciaId, int lancamentoId, CancellationToken cancellationToken)
    {
        Validar.Intervalo(numero, 1, parcelamento.NumeroParcelas, "Número da parcela");

        var ignorar = lancamentoId == 0 ? (int?)null : lancamentoId;
        if (await repository.ExisteParcelaAsync(parcelamento.ParcelamentoId, numero, ignorar, cancellationToken))
            throw new ConflictException($"A parcela {numero}/{parcelamento.NumeroParcelas} de \"{parcelamento.Descricao}\" já tem um lançamento.");

        var mes = await meses.ObterPorIdAsync(mesReferenciaId, cancellationToken);
        var esperado = parcelamento.MesDaParcela(numero);
        if (mes is not null && (mes.Ano != esperado.Year || mes.Mes != esperado.Month))
            throw new ValidationException(
                $"A parcela {numero}/{parcelamento.NumeroParcelas} de \"{parcelamento.Descricao}\" cai em {esperado:MM/yyyy}, mas o lançamento está em {mes.Mes:00}/{mes.Ano}.");
    }

    private static void ValidarStatus(StatusLancamento status)
    {
        if (!Enum.IsDefined(status))
            throw new ValidationException("O campo Status deve ser \"Pago\" ou \"Pendente\".");
    }

    private static NotFoundException NaoEncontrado(int id) => new($"Lançamento {id} não encontrado.");
}
