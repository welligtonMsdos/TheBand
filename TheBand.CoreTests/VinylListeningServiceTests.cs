using TheBand.CoreApplication.Dtos;
using TheBand.CoreApplication.Interfaces;
using TheBand.CoreApplication.Services;

namespace TheBand.CoreTests;

public sealed class VinylListeningServiceTests
{
    [Fact]
    public async Task RegisterListenAsync_IncrementsOncePerRequestAndReturnsPersistedCount()
    {
        IVinylService service = new VinylService(new FakeVinylRepository());

        var vinyl = await service.CreateAsync("owner", Request(), CancellationToken.None);

        Assert.Equal(0L, vinyl.ListenCount);

        Assert.Equal(1L, (await service.RegisterListenAsync(vinyl.Guid, "owner", CancellationToken.None))!.ListenCount);

        Assert.Equal(2L, (await service.RegisterListenAsync(vinyl.Guid, "owner", CancellationToken.None))!.ListenCount);

        Assert.Equal(2L, (await service.GetByGuidAsync(vinyl.Guid, "owner", CancellationToken.None))!.ListenCount);

        Assert.Equal(2L, Assert.Single(await service.GetAllAsync("owner", CancellationToken.None)).ListenCount);

        Assert.Equal(2L, Assert.Single((await service.GetPhotosAsync("owner", 1, CancellationToken.None)).Items).ListenCount);
    }

    [Fact]
    public async Task RegisterListenAsync_IgnoresMissingInactiveAndOtherUsersVinyls()
    {
        IVinylService service = new VinylService(new FakeVinylRepository());

        var vinyl = await service.CreateAsync("owner", Request(), CancellationToken.None);

        Assert.Null(await service.RegisterListenAsync(vinyl.Guid, "other", CancellationToken.None));

        Assert.Equal(0L, (await service.GetByGuidAsync(vinyl.Guid, "owner", CancellationToken.None))!.ListenCount);

        Assert.Null(await service.RegisterListenAsync(Guid.NewGuid(), "owner", CancellationToken.None));

        await service.DeleteAsync(vinyl.Guid, "owner", CancellationToken.None);

        Assert.Null(await service.RegisterListenAsync(vinyl.Guid, "owner", CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_PreservesListenCountInResponseAndStorage()
    {
        IVinylService service = new VinylService(new FakeVinylRepository());

        var vinyl = await service.CreateAsync("owner", Request(), CancellationToken.None);

        await service.RegisterListenAsync(vinyl.Guid, "owner", CancellationToken.None);

        var updated = await service.UpdateAsync(vinyl.Guid, "owner", new UpdateVinylDto("Artist", "Edited", 2021, "photo.jpg", 25), CancellationToken.None);

        Assert.Equal(1L, updated!.ListenCount);

        Assert.Equal("Edited", updated.Album);

        Assert.Equal(1L, (await service.GetByGuidAsync(vinyl.Guid, "owner", CancellationToken.None))!.ListenCount);
    }

    [Fact]
    public async Task GetMostListenedAsync_ReturnsOnlyFiveActiveListenedVinylsOfOwnerInDescendingOrder()
    {
        var repository = new FakeVinylRepository();

        IVinylService service = new VinylService(repository);

        foreach (var count in new long[] { 5, 1, 9, 3, 2, 7, 0 })
        {
            var vinyl = await service.CreateAsync("owner", Request(), CancellationToken.None);

            repository.Items.Single(item => item.Guid == vinyl.Guid).ListenCount = count;
        }

        var inactive = await service.CreateAsync("owner", Request(), CancellationToken.None);

        var other = await service.CreateAsync("other", Request(), CancellationToken.None);

        repository.Items.Single(item => item.Guid == inactive.Guid).ListenCount = 100;

        repository.Items.Single(item => item.Guid == other.Guid).ListenCount = 200;

        await service.DeleteAsync(inactive.Guid, "owner", CancellationToken.None);

        var result = await service.GetMostListenedAsync("owner", CancellationToken.None);

        Assert.Equal([9L, 7L, 5L, 3L, 2L], result.Select(item => item.ListenCount));
    }

    [Fact]
    public async Task GetMostListenedAsync_WithoutListens_ReturnsEmptyCollection()
    {
        IVinylService service = new VinylService(new FakeVinylRepository());

        await service.CreateAsync("owner", Request(), CancellationToken.None);

        Assert.Empty(await service.GetMostListenedAsync("owner", CancellationToken.None));
    }

    [Fact]
    public async Task ListeningOperations_ValidateUserAndGuidAndPropagateCancellation()
    {
        IVinylService service = new VinylService(new FakeVinylRepository());

        await Assert.ThrowsAsync<ArgumentException>(() => service.RegisterListenAsync(Guid.Empty, "owner", CancellationToken.None));

        await Assert.ThrowsAsync<ArgumentException>(() => service.RegisterListenAsync(Guid.NewGuid(), " ", CancellationToken.None));

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetMostListenedAsync(string.Empty, CancellationToken.None));

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetMostListenedAsync("owner", cancellation.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.RegisterListenAsync(Guid.NewGuid(), "owner", cancellation.Token));
    }

    private static CreateVinylDto Request() => new("Artist", "Album", 2020, "photo.jpg", 10);
}
