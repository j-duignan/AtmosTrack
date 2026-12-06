using AtmosTrack.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AtmosTrack.UnitTests.Fixtures;

/// <summary>An isolated in-memory SQLite database with the real model (indexes and FKs enforced).</summary>
internal sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly DbContextOptions<AppDbContext> _options;

    public TestDb()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public AppDbContext NewContext() => new(_options);

    public async Task<string> AddUserAsync(string name = "user")
    {
        await using var db = NewContext();
        var user = new ApplicationUser { Id = Guid.NewGuid().ToString(), UserName = name, NormalizedUserName = name.ToUpperInvariant() };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    public void Dispose() => _connection.Dispose();
}
