using TheBand.CoreApplication.Dtos;
using TheBand.CoreApplication.Interfaces;
using TheBand.CoreApplication.Services;

namespace TheBand.CoreTests;

public sealed class CDListeningServiceTests
{
    [Fact]
    public async Task RegisterListenAsync_IncrementsOncePerRequestAndReturnsPersistedCount()
    {
        ICDService service = new CDService(new FakeCDRepository());

        var cd = await service.CreateAsync("owner", Request(), CancellationToken.None);

        Assert.Equal(0L, cd.ListenCount);

        Assert.Equal(1L, (await service.RegisterListenAsync(cd.Guid, "owner", CancellationToken.None))!.ListenCount);

        Assert.Equal(2L, (await service.RegisterListenAsync(cd.Guid, "owner", CancellationToken.None))!.ListenCount);

        Assert.Equal(2L, (await service.GetByGuidAsync(cd.Guid, "owner", CancellationToken.None))!.ListenCount);

        Assert.Equal(2L, Assert.Single(await service.GetAllAsync("owner", CancellationToken.None)).ListenCount);

    }

    [Fact]
    public async Task RegisterListenAsync_IgnoresMissingInactiveAndOtherUsersCDs()
    {
        ICDService service = new CDService(new FakeCDRepository());

        var cd = await service.CreateAsync("owner", Request(), CancellationToken.None);

        Assert.Null(await service.RegisterListenAsync(cd.Guid, "other", CancellationToken.None));

        Assert.Equal(0L, (await service.GetByGuidAsync(cd.Guid, "owner", CancellationToken.None))!.ListenCount);

        Assert.Null(await service.RegisterListenAsync(Guid.NewGuid(), "owner", CancellationToken.None));

        await service.DeleteAsync(cd.Guid, "owner", CancellationToken.None);

        Assert.Null(await service.RegisterListenAsync(cd.Guid, "owner", CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_PreservesListenCountInResponseAndStorage()
    {
        ICDService service = new CDService(new FakeCDRepository());

        var cd = await service.CreateAsync("owner", Request(), CancellationToken.None);

        await service.RegisterListenAsync(cd.Guid, "owner", CancellationToken.None);

        var updated = await service.UpdateAsync(cd.Guid, "owner", new UpdateCDDto("Artist", "Edited", 2021, "photo.jpg", 25), CancellationToken.None);

        Assert.Equal(1L, updated!.ListenCount);

        Assert.Equal("Edited", updated.Album);

        Assert.Equal(1L, (await service.GetByGuidAsync(cd.Guid, "owner", CancellationToken.None))!.ListenCount);
    }

    [Fact]
    public async Task GetMostListenedAsync_ReturnsOnlyFiveActiveListenedCDsOfOwnerInDescendingOrder()
    {
        var repository = new FakeCDRepository();

        ICDService service = new CDService(repository);

        foreach (var count in new long[] { 5, 1, 9, 3, 2, 7, 0 })
        {
            var cd = await service.CreateAsync("owner", Request(), CancellationToken.None);

            repository.Items.Single(item => item.Guid == cd.Guid).ListenCount = count;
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
        ICDService service = new CDService(new FakeCDRepository());

        await service.CreateAsync("owner", Request(), CancellationToken.None);

        Assert.Empty(await service.GetMostListenedAsync("owner", CancellationToken.None));
    }

    [Fact]
    public async Task ListeningOperations_ValidateUserAndGuidAndPropagateCancellation()
    {
        ICDService service = new CDService(new FakeCDRepository());

        await Assert.ThrowsAsync<ArgumentException>(() => service.RegisterListenAsync(Guid.Empty, "owner", CancellationToken.None));

        await Assert.ThrowsAsync<ArgumentException>(() => service.RegisterListenAsync(Guid.NewGuid(), " ", CancellationToken.None));

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetMostListenedAsync(string.Empty, CancellationToken.None));

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetMostListenedAsync("owner", cancellation.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.RegisterListenAsync(Guid.NewGuid(), "owner", cancellation.Token));
    }

    private static CreateCDDto Request() => new("Artist", "Album", 2020, "photo.jpg", 10);
}
