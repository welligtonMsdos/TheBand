using TheBand.CoreApplication.Dtos;
using TheBand.CoreApplication.Interfaces;
using TheBand.CoreApplication.Services;

namespace TheBand.CoreTests;

public sealed class RandomAlbumServiceTests
{
    private const string Owner = "owner";

    private readonly IVinylService _vinyl = new VinylService(new FakeVinylRepository());

    private readonly ICDService _cd = new CDService(new FakeCDRepository());

    private readonly ICassetteService _cassette = new CassetteService(new FakeCassetteRepository());

    private IRandomAlbumService CreateService() => new RandomAlbumService(_vinyl, _cd, _cassette);

    [Fact]
    public async Task EmptyOrOtherUsersCollection_ReturnsNull()
    {
        var service = CreateService();

        await _vinyl.CreateAsync("other", new("Artist", "Album", 2020, "cover.jpg", 10), default);

        var deleted = await _cd.CreateAsync(Owner, new("Artist", "Album", 2020, "cover.jpg", 10), default);

        await _cd.DeleteAsync(deleted.Guid, Owner, default);

        Assert.Null(await service.GetRandomAsync(Owner, default));
    }

    [Theory]
    [InlineData("vinyl")]
    [InlineData("cd")]
    [InlineData("k7")]
    public async Task SingleAlbum_ReturnsMetadataAndCurrentRankingCount(string format)
    {
        Guid guid;

        switch (format)
        {
            case "vinyl":
                guid = (await _vinyl.CreateAsync(Owner, new("Artist", "Album", 2020, "cover.jpg", 10), default)).Guid;

                await _vinyl.RegisterListenAsync(guid, Owner, default);

                Assert.Equal(guid, Assert.Single(await _vinyl.GetMostListenedAsync(Owner, default)).Guid);

                break;

            case "cd":
                guid = (await _cd.CreateAsync(Owner, new("Artist", "Album", 2020, "cover.jpg", 10), default)).Guid;

                await _cd.RegisterListenAsync(guid, Owner, default);

                Assert.Equal(guid, Assert.Single(await _cd.GetMostListenedAsync(Owner, default)).Guid);

                break;

            default:
                guid = (await _cassette.CreateAsync(Owner, new("Artist", "Album", 2020, "cover.jpg", 10), default)).Guid;

                await _cassette.RegisterListenAsync(guid, Owner, default);

                Assert.Equal(guid, Assert.Single(await _cassette.GetMostListenedAsync(Owner, default)).Guid);

                break;
        }

        var result = await CreateService().GetRandomAsync(Owner, default, guid, format);

        Assert.Equal(new RandomAlbumDto(guid, format, "Artist", "Album", 2020, "cover.jpg", 1), result);
    }

    [Fact]
    public async Task PreviousAlbum_IsExcludedWhenAnAlternativeExists()
    {
        var vinyl = await _vinyl.CreateAsync(Owner, new("Artist", "LP", 2020, "lp.jpg", 10), default);

        var cd = await _cd.CreateAsync(Owner, new("Artist", "CD", 2020, "cd.jpg", 10), default);

        var service = CreateService();

        Assert.Equal(cd.Guid, (await service.GetRandomAsync(Owner, default, vinyl.Guid, "vinyl"))!.Guid);

        Assert.Equal(vinyl.Guid, (await service.GetRandomAsync(Owner, default, cd.Guid, "cd"))!.Guid);
    }

    [Fact]
    public async Task InvalidUserAndCancellation_AreRejected()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetRandomAsync("", default));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.GetRandomAsync(Owner, new CancellationToken(true)));
    }
}
