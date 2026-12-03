using PoupeApp.Application.Common;
using PoupeApp.Application.Common.Exceptions;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;
using PoupeApp.Domain.Enums;

namespace PoupeApp.Application.Parcelamentos;

public class ParcelamentoService(
    IParcelamentoRepository repository,
    ILancamentoRepository lancamentos,
    IMesReferenciaRepository meses,
    ICategoriaRepository categorias,
    IConfiguracaoRepository configuracoes,
    TimeProvider tempo,
    IUnitOfWork unitOfWork) : IParcelamentoService
{
    public const int TamanhoMaximoDescricao = 150;
    public const int MaximoParcelas = 600;
    public const string CategoriaPadrao = "Parcelamentos";

    private DateTime Hoje => tempo.GetLocalNow().Date;

    public async Task<IReadOnlyList<ParcelamentoDto>> ListarAsync(CancellationToken cancellationToken = default) =>
        (await repository.ListarAsync(cancellationToken)).Select(p => ParcelamentoDto.De(p, Hoje)).ToList();

    public async Task<ParcelamentoDto> ObterPorIdAsync(int id, CancellationToken cancellationToken = default) =>
        ParcelamentoDto.De(await ObterAsync(id, cancellationToken), Hoje);

    public async Task<ParcelamentoDto> CriarAsync(SalvarParcelamentoRequest request, CancellationToken cancellationToken = default)
    {
        var parcelamento = new Parcelamento();
        Aplicar(parcelamento, request);
        repository.Adicionar(parcelamento);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ParcelamentoDto.De(parcelamento, Hoje);
    }

    public async Task<ParcelamentoDto> AtualizarAsync(int id, SalvarParcelamentoRequest request, CancellationToken cancellationToken = default)
    {
        var parcelamento = await ObterAsync(id, cancellationToken);
        Aplicar(parcelamento, request);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ParcelamentoDto.De(parcelamento, Hoje);
    }

    public async Task ExcluirAsync(int id, CancellationToken cancellationToken = default)
    {
        var parcelamento = await ObterAsync(id, cancellationToken);
        repository.Remover(parcelamento);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<GerarLancamentosResultado> GerarLancamentosAsync(int id, GerarLancamentosRequest request, CancellationToken cancellationToken = default)
    {
        var parcelamento = await ObterAsync(id, cancellationToken);
        var categoriaId = await CategoriaDosLancamentosAsync(request.CategoriaId, cancellationToken);
        var existentes = (await lancamentos.NumerosDeParcelaAsync(id, cancellationToken)).ToHashSet();

        decimal? rendaBase = null; // só busca a configuração se precisar criar algum mês
        int criados = 0, mesesCriados = 0;
        var mesesNovos = new Dictionary<(int Ano, int Mes), MesReferencia>();

        for (var numero = 1; numero <= parcelamento.NumeroParcelas; numero++)
        {
            if (existentes.Contains(numero))
                continue;

            var data = parcelamento.MesDaParcela(numero);
            var chave = (data.Year, data.Month);
            if (!mesesNovos.TryGetValue(chave, out var mes))
            {
                mes = await meses.ObterPorAnoMesAsync(data.Year, data.Month, cancellationToken);
                if (mes is null)
                {
                    rendaBase ??= (await configuracoes.ObterAsync(cancellationToken))?.RendaMensalBase ?? 0m;
                    mes = new MesReferencia { Ano = data.Year, Mes = data.Month, RendaBase = rendaBase.Value };
                    meses.Adicionar(mes);
                    mesesCriados++;
                }
                mesesNovos[chave] = mes;
            }

            lancamentos.Adicionar(new Lancamento
            {
                Descricao = parcelamento.Descricao,
                Valor = parcelamento.ValorParcela,
                Status = StatusLancamento.Pendente,
                MesReferencia = mes,
                CategoriaId = categoriaId,
                Parcelamento = parcelamento,
                NumeroParcela = numero
            });
            criados++;
        }

        if (criados > 0)
            await unitOfWork.SaveChangesAsync(cancellationToken);

        return new GerarLancamentosResultado(criados, existentes.Count, mesesCriados);
    }

    private async Task<int> CategoriaDosLancamentosAsync(int? categoriaId, CancellationToken cancellationToken)
    {
        if (categoriaId is int id)
        {
            if (!await categorias.ExisteAsync(id, cancellationToken))
                throw new ValidationException($"A categoria {id} não existe.");
            return id;
        }

        var padrao = await categorias.ObterPorNomeAsync(CategoriaPadrao, cancellationToken)
            ?? throw new ValidationException($"Informe a categoria dos lançamentos (não existe a categoria \"{CategoriaPadrao}\").");
        return padrao.CategoriaId;
    }

    private async Task<Parcelamento> ObterAsync(int id, CancellationToken cancellationToken) =>
        await repository.ObterPorIdAsync(id, cancellationToken)
        ?? throw new NotFoundException($"Parcelamento {id} não encontrado.");

    private static void Aplicar(Parcelamento parcelamento, SalvarParcelamentoRequest request)
    {
        parcelamento.Descricao = Validar.Texto(request.Descricao, "Descrição", TamanhoMaximoDescricao);
        Validar.NaoNegativo(request.ValorParcela, "Valor da parcela");
        Validar.Intervalo(request.NumeroParcelas, 1, MaximoParcelas, "Número de parcelas");

        parcelamento.ValorParcela = request.ValorParcela;
        parcelamento.NumeroParcelas = request.NumeroParcelas;
        // Sempre o dia 1 do mês da primeira parcela
        parcelamento.PrimeiraParcela = new DateTime(request.PrimeiraParcela.Year, request.PrimeiraParcela.Month, 1);
    }
}
