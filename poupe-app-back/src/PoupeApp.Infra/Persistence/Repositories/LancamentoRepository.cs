using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Application.Common.Paginacao;
using PoupeApp.Application.Lancamentos;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Infra.Persistence.Repositories;

public class LancamentoRepository(AppDbContext context) : Repository<Lancamento>(context), ILancamentoRepository
{
    public async Task<IReadOnlyList<Lancamento>> ListarPorMesAsync(int mesReferenciaId, CancellationToken cancellationToken = default) =>
        await ComRelacionamentos()
            .Where(l => l.MesReferenciaId == mesReferenciaId)
            .OrderBy(l => l.LancamentoId)
            .ToListAsync(cancellationToken);

    public async Task<Pagina<Lancamento>> ListarAsync(FiltroLancamentos filtro, CancellationToken cancellationToken = default)
    {
        var consulta = ComRelacionamentos();
        if (filtro.Ano is int ano)
            consulta = consulta.Where(l => l.MesReferencia!.Ano == ano);
        if (filtro.CategoriaId is int categoriaId)
            consulta = consulta.Where(l => l.CategoriaId == categoriaId);
        if (filtro.Status is { } status)
            consulta = consulta.Where(l => l.Status == status);

        var total = await consulta.CountAsync(cancellationToken);

        // Ordem estável: ano, mês e ordem de criação
        consulta = consulta.OrderBy(l => l.MesReferencia!.Ano).ThenBy(l => l.MesReferencia!.Mes).ThenBy(l => l.LancamentoId);

        if (filtro.Pagina is int pagina)
        {
            var tamanho = filtro.TamanhoPagina ?? FiltroLancamentos.TamanhoPaginaPadrao;
            consulta = consulta.Skip((pagina - 1) * tamanho).Take(tamanho);
        }

        return new Pagina<Lancamento>(await consulta.ToListAsync(cancellationToken), total);
    }

    public Task<Lancamento?> ObterCompletoAsync(int id, CancellationToken cancellationToken = default) =>
        ComRelacionamentos().FirstOrDefaultAsync(l => l.LancamentoId == id, cancellationToken);

    public Task<bool> ExisteParcelaAsync(int parcelamentoId, int numeroParcela, int? ignorarId = null, CancellationToken cancellationToken = default) =>
        Set.AnyAsync(l => l.ParcelamentoId == parcelamentoId && l.NumeroParcela == numeroParcela
            && (ignorarId == null || l.LancamentoId != ignorarId), cancellationToken);

    public async Task<IReadOnlyList<int>> NumerosDeParcelaAsync(int parcelamentoId, CancellationToken cancellationToken = default) =>
        await Set.Where(l => l.ParcelamentoId == parcelamentoId && l.NumeroParcela != null)
            .Select(l => l.NumeroParcela!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

    private IQueryable<Lancamento> ComRelacionamentos() =>
        Set.AsNoTracking()
            .Include(l => l.MesReferencia)
            .Include(l => l.Categoria)
            .Include(l => l.Parcelamento);
}
