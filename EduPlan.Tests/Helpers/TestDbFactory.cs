using EduPlan.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EduPlan.Tests.Helpers;

public sealed class TestDbFactory : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public ApplicationDbContext Context { get; }

    public TestDbFactory()
    {
        _connection = new SqliteConnection(
            "Data Source=:memory:");

        _connection.Open();

        var options = new DbContextOptionsBuilder<
            ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new ApplicationDbContext(options);

        Context.Database.EnsureCreated();
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}