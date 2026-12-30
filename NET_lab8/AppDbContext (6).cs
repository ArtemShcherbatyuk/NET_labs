using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.Tests;

// Окрема порожня база SQLite в пам'яті для кожного тесту
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDb()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        Context = new AppDbContext(options);
        Context.Database.EnsureCreated();

        Context.Roles.AddRange(
            new Role { Name = RoleNames.Admin },
            new Role { Name = RoleNames.Staff },
            new Role { Name = RoleNames.Customer });
        Context.SaveChanges();
    }

    public AppDbContext Context { get; }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
