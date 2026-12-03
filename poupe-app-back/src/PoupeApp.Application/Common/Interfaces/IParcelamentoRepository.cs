using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Common.Interfaces;

public interface IParcelamentoRepository : IRepository<Parcelamento>
{
    Task<IReadOnlyList<Parcelamento>> ListarAsync(CancellationToken cancellationToken = default);
}
