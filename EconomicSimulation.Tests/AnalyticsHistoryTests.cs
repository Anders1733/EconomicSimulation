using EconomicSimulation.Nucleus.Engine;
using EconomicSimulation.Nucleus.Observation;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>Юнит-тесты кольцевого буфера аналитической истории.</summary>
public sealed class AnalyticsHistoryTests
{
    private static HistoryPoint P(int tick) => new HistoryPoint { Tick = tick };

    [Fact]
    public void Add_UnderCapacity_KeepsAllInOrder()
    {
        var h = new AnalyticsHistory(3);
        h.Add(P(1));
        h.Add(P(2));
        h.Add(P(3));

        Assert.Equal(3, h.Count);
        Assert.Equal(new[] { 1, 2, 3 }, h.Points().Select(p => p.Tick));
    }

    [Fact]
    public void Add_OverCapacity_DropsOldest()
    {
        var h = new AnalyticsHistory(3);
        for (var t = 1; t <= 5; t++) h.Add(P(t));

        Assert.Equal(3, h.Count);
        Assert.Equal(3, h.Capacity);
        Assert.Equal(new[] { 3, 4, 5 }, h.Points().Select(p => p.Tick));
    }

    [Fact]
    public void Reset_ClearsHistory()
    {
        var h = new AnalyticsHistory(5);
        h.Add(P(1));
        h.Add(P(2));

        h.Reset();

        Assert.Equal(0, h.Count);
        Assert.Empty(h.Points());
    }

    [Fact]
    public void Reset_ThenAdd_WritesFromStart()
    {
        var h = new AnalyticsHistory(2);
        h.Add(P(1));
        h.Add(P(2));
        h.Add(P(3));    // вытесняет точку 1
        h.Reset();
        h.Add(P(7));

        Assert.Equal(new[] { 7 }, h.Points().Select(p => p.Tick));
    }
}