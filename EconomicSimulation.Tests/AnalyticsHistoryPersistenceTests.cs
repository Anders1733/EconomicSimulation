using EconomicSimulation.Nucleus.Engine;
using EconomicSimulation.Nucleus.Observation;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>
/// Персистентность истории аналитики (SqliteWorldRepository.History):
/// roundtrip, инкрементальность без дублей, ограниченное окно, очистка.
/// </summary>
public sealed class AnalyticsHistoryPersistenceTests : RepositoryTestBase
{
    private static HistoryPoint Point(int tick, double gini = 0.4) => new HistoryPoint
    {
        Tick = tick,
        MoneySupply = 1000m + tick,
        UnemploymentRate = tick,
        Gini = gini,
        PriceLevel = 1.0 + tick * 0.01,
        Prices = new Dictionary<string, double> { ["food"] = 8.0 + tick },
        BusinessCash = new Dictionary<int, decimal> { [1] = 50m + tick }
    };

    [Fact]
    public void PersistAndLoad_RoundTrips()
    {
        Repo.PersistHistory(new[] { Point(1), Point(2), Point(3) }, 3, 1000);

        var loaded = Repo.LoadHistory(1000);
        Assert.Equal(3, loaded.Count);
        Assert.Equal(new[] { 1, 2, 3 }, loaded.Select(p => p.Tick));
        Assert.Equal(0.4, loaded[1].Gini);
        Assert.Equal(8.0 + 2, loaded[1].Prices["food"]);
        Assert.Equal(50m + 2, loaded[1].BusinessCash[1]);
    }

    [Fact]
    public void PersistHistory_OverlappingBuffer_NoDuplicates()
    {
        // Второй вызов с перекрывающимся буфером дописывает только новые тики.
        Repo.PersistHistory(new[] { Point(1), Point(2) }, 2, 1000);
        Repo.PersistHistory(new[] { Point(2), Point(3) }, 3, 1000);

        var loaded = Repo.LoadHistory(1000);
        Assert.Equal(new[] { 1, 2, 3 }, loaded.Select(p => p.Tick));
    }

    [Fact]
    public void PersistHistory_BoundedWindow()
    {
        // capacity=2: после записи тиков 1..4 остаются только последние два (3, 4).
        Repo.PersistHistory(new[] { Point(1), Point(2), Point(3), Point(4) }, 4, 2);

        var loaded = Repo.LoadHistory(1000);
        Assert.Equal(new[] { 3, 4 }, loaded.Select(p => p.Tick));
    }

    [Fact]
    public void LoadHistory_RespectsCapacity()
    {
        Repo.PersistHistory(new[] { Point(1), Point(2), Point(3) }, 3, 1000);
        var loaded = Repo.LoadHistory(2);
        Assert.Equal(new[] { 2, 3 }, loaded.Select(p => p.Tick));
    }

    [Fact]
    public void ClearHistory_Empties()
    {
        Repo.PersistHistory(new[] { Point(1), Point(2) }, 2, 1000);
        Repo.ClearHistory();
        Assert.Empty(Repo.LoadHistory(1000));
    }
}