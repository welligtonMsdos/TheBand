using TheBand.CoreApplication.Dtos;
using TheBand.CoreApplication.Interfaces;

namespace TheBand.CoreApplication.Services;

public sealed class RandomAlbumService(
    IVinylService vinylService,
    ICDService cdService,
    ICassetteService cassetteService) : IRandomAlbumService
{
    public async Task<RandomAlbumDto?> GetRandomAsync(
        string userId,
        CancellationToken cancellationToken,
        Guid previousGuid = default,
        string previousFormat = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        cancellationToken.ThrowIfCancellationRequested();

        var vinyls = await vinylService.GetAllAsync(userId, cancellationToken);

        var cds = await cdService.GetAllAsync(userId, cancellationToken);

        var cassettes = await cassetteService.GetAllAsync(userId, cancellationToken);

        var albums = vinyls.Select(album => new RandomAlbumDto(
                album.Guid, "vinyl", album.Artist, album.Album, album.Year, album.Photo, album.ListenCount))
            .Concat(cds.Select(album => new RandomAlbumDto(
                album.Guid, "cd", album.Artist, album.Album, album.Year, album.Photo, album.ListenCount)))
            .Concat(cassettes.Select(album => new RandomAlbumDto(
                album.Guid, "k7", album.Artist, album.Album, album.Year, album.Photo, album.ListenCount)))
            .ToList();

        cancellationToken.ThrowIfCancellationRequested();

        if (albums.Count == 0)
            return null;

        if (albums.Count > 1)
            albums.RemoveAll(album => album.Guid == previousGuid && album.Format == previousFormat);

        return albums[Random.Shared.Next(albums.Count)];
    }
}
