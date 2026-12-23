using TheBand.CoreApplication.Dtos;

namespace TheBand.CoreApplication.Interfaces;

public interface IRandomAlbumService
{
    Task<RandomAlbumDto?> GetRandomAsync(
        string userId,
        CancellationToken cancellationToken,
        Guid previousGuid = default,
        string previousFormat = "");
}
