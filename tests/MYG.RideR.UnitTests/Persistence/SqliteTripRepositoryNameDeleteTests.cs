using Microsoft.Data.Sqlite;
using MYG.RideR.Core.Domain;
using MYG.RideR.Infrastructure.Persistence;

namespace MYG.RideR.UnitTests.Persistence;

public sealed class SqliteTripRepositoryNameDeleteTests : IDisposable
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"myg-name-{Guid.NewGuid():N}.db");

    private string ConnectionString => new SqliteConnectionStringBuilder { DataSource = _path }.ToString();

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_path))
            File.Delete(_path);
    }

    private static Trip CompletedTrip(DateTimeOffset start)
    {
        var trip = Trip.Start(start);
        trip.AddSample(new LocationSample(41.0, 29.0, start, 10, 5));
        trip.AddSample(new LocationSample(41.01, 29.0, start.AddMinutes(1), 10, 5));
        trip.Complete(start.AddMinutes(2));
        return trip;
    }

    private long Count(string sql, Guid id)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$id", id.ToString());
        return (long)cmd.ExecuteScalar()!;
    }

    [Fact]
    public async Task SchemaWithoutNameColumn_IsMigrated_AndTripKeepsItsData()
    {
        var id = Guid.NewGuid();
        using (var connection = new SqliteConnection(ConnectionString))
        {
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE Trips (
                    Id TEXT PRIMARY KEY, StartedAt TEXT NOT NULL, EndedAt TEXT NULL,
                    DistanceM REAL NULL, MaxSpeedKmh REAL NULL, StoppedSeconds REAL NULL);
                INSERT INTO Trips VALUES ($id, $start, $end, 1500, 72, 30);
                """;
            cmd.Parameters.AddWithValue("$id", id.ToString());
            cmd.Parameters.AddWithValue("$start", T0.ToString("O"));
            cmd.Parameters.AddWithValue("$end", T0.AddMinutes(2).ToString("O"));
            cmd.ExecuteNonQuery();
        }

        var repo = new SqliteTripRepository(ConnectionString);
        var header = Assert.Single(await repo.ListHeadersAsync());

        Assert.Equal(id, header.Id);
        Assert.Null(header.Name);
        Assert.Equal(1.5, header.DistanceKm, 6);
        Assert.Equal(72, header.MaximumSpeedKmh);
        Assert.Equal(T0.AddMinutes(2), header.EndedAt);

        await repo.RenameAsync(id, "Eski");
        Assert.Equal("Eski", await repo.GetNameAsync(id));
    }

    [Fact]
    public async Task Rename_TrimsAndStoresName_AndEmptyClearsToNull()
    {
        var repo = new SqliteTripRepository(ConnectionString);
        var trip = CompletedTrip(T0);
        await repo.SaveAsync(trip);

        await repo.RenameAsync(trip.Id, "  Sahil turu  ");
        Assert.Equal("Sahil turu", Assert.Single(await repo.ListHeadersAsync()).Name);

        await repo.RenameAsync(trip.Id, "   ");
        Assert.Null(Assert.Single(await repo.ListHeadersAsync()).Name);
        Assert.Equal(1, Count("SELECT COUNT(*) FROM Trips WHERE Id = $id AND Name IS NULL", trip.Id));
    }

    [Fact]
    public async Task Name_SurvivesCompleteAndSave()
    {
        var repo = new SqliteTripRepository(ConnectionString);
        var id = Guid.NewGuid();
        await repo.CreateAsync(id, T0);
        await repo.RenameAsync(id, "İşe gidiş");

        await repo.CompleteAsync(id, T0.AddMinutes(5));
        Assert.Equal("İşe gidiş", await repo.GetNameAsync(id));

        await repo.SaveAsync((await repo.GetAsync(id))!);
        Assert.Equal("İşe gidiş", await repo.GetNameAsync(id));
    }

    [Fact]
    public async Task Delete_RemovesTripAndSamples_AndLeavesOthers()
    {
        var repo = new SqliteTripRepository(ConnectionString);
        var doomed = CompletedTrip(T0);
        var kept = CompletedTrip(T0.AddDays(1));
        await repo.SaveAsync(doomed);
        await repo.SaveAsync(kept);
        await repo.RenameAsync(kept.Id, "Kalan");

        await repo.DeleteAsync(doomed.Id);

        Assert.Null(await repo.GetAsync(doomed.Id));
        Assert.Equal(0, Count("SELECT COUNT(*) FROM Samples WHERE TripId = $id", doomed.Id));
        var header = Assert.Single(await repo.ListHeadersAsync());
        Assert.Equal(kept.Id, header.Id);
        Assert.Equal("Kalan", header.Name);
        Assert.Equal(2, (await repo.GetAsync(kept.Id))!.Route.Samples.Count);
    }
}
