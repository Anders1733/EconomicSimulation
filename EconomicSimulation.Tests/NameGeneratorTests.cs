using EconomicSimulation.Infrastructure.Names;
using Microsoft.Data.Sqlite;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>Тесты генератора имён: детерминированность и graceful fallback.</summary>
public sealed class NameGeneratorTests : IDisposable
{
    private readonly string _dbPath;

    public NameGeneratorTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"es_names_{Guid.NewGuid():N}.db");
    }

    public void Dispose()
    {
        try { File.Delete(_dbPath); } catch { }
    }

    [Fact]
    public void Fallback_IsDeterministic_ForSameSeed()
    {
        var gen1 = new NameGenerator("Data Source=:memory:");
        var gen2 = new NameGenerator("Data Source=:memory:");

        var a1 = gen1.Next("FirstName");
        var b1 = gen2.Next("FirstName");
        Assert.Equal(a1, b1);

        var a2 = gen1.Next("LastName");
        var b2 = gen2.Next("LastName");
        Assert.Equal(a2, b2);

        Assert.StartsWith("Name", a1);
        Assert.StartsWith("Family", a2);
    }

    [Fact]
    public void SeededNames_AreChosenFromLookup()
    {
        using var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE NameLookup (
                Id       INTEGER PRIMARY KEY AUTOINCREMENT,
                Category TEXT NOT NULL,
                Value    TEXT NOT NULL
            );
            INSERT INTO NameLookup (Category, Value) VALUES ('FirstName', 'Alice');
            INSERT INTO NameLookup (Category, Value) VALUES ('FirstName', 'Bob');
            INSERT INTO NameLookup (Category, Value) VALUES ('FirstName', 'Carol');";
        cmd.ExecuteNonQuery();

        var gen = new NameGenerator($"Data Source={_dbPath}");
        var name = gen.Next("FirstName");
        Assert.Contains(name, new[] { "Alice", "Bob", "Carol" });
    }

    [Fact]
    public void MissingTable_FallsBackGracefully()
    {
        // Файл БД существует, но таблицы NameLookup нет → fallback, без исключения.
        var gen = new NameGenerator($"Data Source={_dbPath}");
        var name = gen.Next("FirstName");
        Assert.StartsWith("Name", name);
    }
}