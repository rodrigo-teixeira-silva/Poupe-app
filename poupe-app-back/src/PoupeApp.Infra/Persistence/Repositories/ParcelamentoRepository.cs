using Microsoft.EntityFrameworkCore;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Infra.Persistence.Repositories;

public class ParcelamentoRepository(AppDbContext context) : Repository<Parcelamento>(context), IParcelamentoRepository
{
    public async Task<IReadOnlyList<Parcelamento>> ListarAsync(CancellationToken cancellationToken = default) =>
        await Set.AsNoTracking().OrderBy(p => p.PrimeiraParcela).ThenBy(p => p.Descricao).ToListAsync(cancellationToken);
}
