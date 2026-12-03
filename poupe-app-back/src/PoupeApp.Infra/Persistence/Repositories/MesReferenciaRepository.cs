using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Infra.Persistence.Repositories;

public class MesReferenciaRepository(AppDbContext context) : Repository<MesReferencia>(context), IMesReferenciaRepository
{
    public async Task<IReadOnlyList<MesReferencia>> ListarAsync(int? ano = null, CancellationToken cancellationToken = default) =>
        await Set.AsNoTracking()
            .Include(m => m.Lancamentos)
            .Where(m => ano == null || m.Ano == ano)
            .OrderBy(m => m.Ano).ThenBy(m => m.Mes)
            .ToListAsync(cancellationToken);

    public Task<MesReferencia?> ObterComLancamentosAsync(int id, CancellationToken cancellationToken = default) =>
        Set.AsNoTracking()
            .Include(m => m.Lancamentos)
            .FirstOrDefaultAsync(m => m.MesReferenciaId == id, cancellationToken);

    public async Task<IReadOnlyList<MesReferencia>> ListarAPartirDeAsync(int ano, int mes, CancellationToken cancellationToken = default) =>
        await Set.Where(m => m.Ano > ano || (m.Ano == ano && m.Mes >= mes))
            .OrderBy(m => m.Ano).ThenBy(m => m.Mes)
            .ToListAsync(cancellationToken);

    public Task<MesReferencia?> ObterPorAnoMesAsync(int ano, int mes, CancellationToken cancellationToken = default) =>
        Set.FirstOrDefaultAsync(m => m.Ano == ano && m.Mes == mes, cancellationToken);

    public Task<bool> ExisteAsync(int ano, int mes, int? ignorarId = null, CancellationToken cancellationToken = default) =>
        Set.AnyAsync(m => m.Ano == ano && m.Mes == mes && (ignorarId == null || m.MesReferenciaId != ignorarId), cancellationToken);
}
