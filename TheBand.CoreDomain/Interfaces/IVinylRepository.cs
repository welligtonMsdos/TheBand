using TheBand.CoreDomain.Entities;

namespace TheBand.CoreDomain.Interfaces;

public interface IVinylRepository
{
    Task AddAsync(Vinyl vinyl, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Vinyl>> GetAllAsync(string userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Vinyl>> GetPhotosAsync(string userId, long offset, int pageSize, CancellationToken cancellationToken);

    Task<long> CountActiveAsync(string userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Vinyl>> GetMostExpensiveAsync(string userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Vinyl>> GetThreeCheapestAsync(string userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Vinyl>> GetMostListenedAsync(string userId, CancellationToken cancellationToken);

    Task<Vinyl?> RegisterListenAsync(Guid guid, string userId, CancellationToken cancellationToken);

    Task<Vinyl?> GetByGuidAsync(Guid guid, string userId, CancellationToken cancellationToken);

    Task<bool> UpdateAsync(Vinyl vinyl, string userId, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid guid, string userId, CancellationToken cancellationToken);
}
