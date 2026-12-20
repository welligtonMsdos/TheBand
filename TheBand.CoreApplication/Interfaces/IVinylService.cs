using TheBand.CoreApplication.Dtos;

namespace TheBand.CoreApplication.Interfaces;

public interface IVinylService
{
    Task<VinylDto> CreateAsync(string userId, CreateVinylDto request, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<VinylDto>> GetAllAsync(string userId, CancellationToken cancellationToken);

    Task<VinylPhotoPageDto> GetPhotosAsync(string userId, int page, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<VinylDto>> GetMostExpensiveAsync(string userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<VinylDto>> GetThreeCheapestAsync(string userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<VinylDto>> GetMostListenedAsync(string userId, CancellationToken cancellationToken);

    Task<VinylDto?> RegisterListenAsync(Guid guid, string userId, CancellationToken cancellationToken);

    Task<VinylDto?> GetByGuidAsync(Guid guid, string userId, CancellationToken cancellationToken);

    Task<VinylDto?> UpdateAsync(Guid guid, string userId, UpdateVinylDto request, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid guid, string userId, CancellationToken cancellationToken);
}
