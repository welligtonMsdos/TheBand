using Microsoft.EntityFrameworkCore;
using Npgsql;
using TheBand.CoreDomain.Entities;
using TheBand.CoreDomain.Interfaces;
using TheBand.CoreInfrastructure.Data;
using TheBand.CoreInfrastructure.Repositories;

namespace TheBand.CoreTests;

public sealed class VinylListeningRepositoryIntegrationTests
{
    [PostgresFact]
    public async Task ListeningOperations_PersistConcurrentClicksAndRankOnlyOwnersActiveListenedVinyls()
    {
        var connectionString = Environment.GetEnvironmentVariable(PostgresFactAttribute.ConnectionVariable)!;

        var schema = $"test_vinyl_{Guid.NewGuid():N}";

        await using var adminSource = NpgsqlDataSource.Create(connectionString);

        await ExecuteAsync(adminSource, $"CREATE SCHEMA {schema};");

        try
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString) { SearchPath = schema };

            await using var source = NpgsqlDataSource.Create(builder.ConnectionString);

            await ExecuteAsync(source, """
                CREATE TABLE "Vinyl" (
                    "Guid" uuid PRIMARY KEY,
                    "Artist" varchar(50) NOT NULL,
                    "Album" varchar(50) NOT NULL,
                    "Year" integer NOT NULL,
                    "Photo" varchar(255) NOT NULL,
                    "Price" numeric(10,2) NOT NULL,
                    "Active" boolean NOT NULL,
                    "UserId" varchar(50) NOT NULL
                );
                INSERT INTO "Vinyl" VALUES ('00000000-0000-0000-0000-000000000001', 'Artist', 'Old vinyl', 2020, 'photo.jpg', 10, TRUE, 'owner');
                """);

            var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "001_add_vinyl_listen_count.sql"));

            await ExecuteAsync(source, script);

            await using var context = new CoreContext(new DbContextOptionsBuilder<CoreContext>().UseNpgsql(source).Options);

            IVinylRepository repository = new VinylRepository(context, source);

            var oldGuid = Guid.Parse("00000000-0000-0000-0000-000000000001");

            Assert.Equal(0L, (await repository.GetByGuidAsync(oldGuid, "owner", CancellationToken.None))!.ListenCount);

            Assert.Empty(await repository.GetMostListenedAsync("owner", CancellationToken.None));

            var results = await Task.WhenAll(Enumerable.Range(0, 20)
                .Select(_ => repository.RegisterListenAsync(oldGuid, "owner", CancellationToken.None)));

            Assert.Equal(Enumerable.Range(1, 20).Select(value => (long)value), results.Select(item => item!.ListenCount).Order());

            Assert.Equal(20L, (await repository.GetByGuidAsync(oldGuid, "owner", CancellationToken.None))!.ListenCount);

            Assert.Null(await repository.RegisterListenAsync(oldGuid, "other", CancellationToken.None));

            Assert.Null(await repository.RegisterListenAsync(Guid.NewGuid(), "owner", CancellationToken.None));

            foreach (var count in new long[] { 0, 2, 3, 4, 5, 6, 7 })
            {
                await repository.AddAsync(CreateVinyl("owner", count), CancellationToken.None);
            }

            var inactive = CreateVinyl("owner", 100, active: false);

            await repository.AddAsync(inactive, CancellationToken.None);

            await repository.AddAsync(CreateVinyl("other", 200), CancellationToken.None);

            Assert.Null(await repository.RegisterListenAsync(inactive.Guid, "owner", CancellationToken.None));

            Assert.Equal([20L, 7L, 6L, 5L, 4L], (await repository.GetMostListenedAsync("owner", CancellationToken.None)).Select(item => item.ListenCount));

            Assert.Equal(20L, (await repository.GetAllAsync("owner", CancellationToken.None)).Single(item => item.Guid == oldGuid).ListenCount);

            Assert.Equal(20L, (await repository.GetPhotosAsync("owner", 0, 10, CancellationToken.None)).Single(item => item.Guid == oldGuid).ListenCount);

            var edited = CreateVinyl("owner", 0);

            edited.Guid = oldGuid;

            Assert.True(await repository.UpdateAsync(edited, "owner", CancellationToken.None));

            await ExecuteAsync(source, script);

            Assert.Equal(20L, (await repository.GetByGuidAsync(oldGuid, "owner", CancellationToken.None))!.ListenCount);
        }
        finally
        {
            await ExecuteAsync(adminSource, $"DROP SCHEMA {schema} CASCADE;");
        }
    }

    private static Vinyl CreateVinyl(string userId, long count, bool active = true) => new()
    {
        Guid = Guid.NewGuid(), Artist = "Artist", Album = "Album", Year = 2020,
        Photo = "photo.jpg", Price = 10, Active = active, UserId = userId, ListenCount = count
    };

    private static async Task ExecuteAsync(NpgsqlDataSource source, string sql)
    {
        await using var command = source.CreateCommand(sql);

        await command.ExecuteNonQueryAsync();
    }
}

public sealed class PostgresFactAttribute : FactAttribute
{
    public const string ConnectionVariable = "THEBAND_TEST_POSTGRES";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
            Skip = $"Set {ConnectionVariable} to an isolated PostgreSQL test database to enable this test.";
    }
}
