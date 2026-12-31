using EconomicSimulation.Nucleus.Setup;
using EconomicSimulation.Nucleus.Engine;
using EconomicSimulation.Nucleus.Observation;
using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Money;
using EconomicSimulation.Orbits.Persistence;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>
/// Golden-master: два одинаково настроенных мира должны эволюционировать
/// в идентичное состояние за N тиков, а инвариант денежной массы должен
/// держаться на каждом тике.
/// </summary>
public sealed class GoldenMasterTests
{
    private const int TickCount = 30;

    private static (World, SimulationEngine) CreateDeterministicPair()
    {
        // NameGenerator на :memory: БД → детерминированные fallback-имена (таблицы NameLookup нет).
        var names = new NameGenerator("Data Source=:memory:");
        var builder = new SimulationBuilder(names);
        var world = builder.Build(o =>
        {
            o.InitialResidents = 8;
            o.InitialBusinesses = 3;
            o.InitialResidentMoney = 500m;
            o.InitialTreasury = 500m;
        });
        return (world, new SimulationEngine(names));
    }

    private static string Fingerprint(World world)
    {
        var residents = string.Join(";", world.Residents
            .OrderBy(r => r.Id)
            .Select(r => $"{r.Id}|{r.Money:F4}|{r.AverageIncome:F4}|{r.ChildrenCount}|{r.CurrentJobId?.ToString() ?? "-"}|{r.IncomeThisTick:F4}"));
        var businesses = string.Join(";", world.Businesses
            .OrderBy(b => b.Id)
            .Select(b => $"{b.Id}|{b.Cash:F4}|{b.DistressLevel}|{b.ProfitStreak}|{(b.WageShortfall ? 1 : 0)}|{b.Quality:F4}|{b.Jobs.Count}|{string.Join(",", b.Inventory.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}:{kv.Value:F4}"))}"));
        var cartels = string.Join(";", world.Cartels
            .OrderBy(c => c.Id)
            .Select(c => $"{c.Id}|{c.PriceMultiplier:F4}|{string.Join(",", c.MemberBusinessIds)}"));
        var resources = string.Join(";", world.Resources
            .OrderBy(r => r.Id, StringComparer.Ordinal)
            .Select(r => $"{r.Id}|{r.AvailableSupply:F4}"));

        return $"{world.Tick}|{world.Rng.State}|{world.TotalMoneySupply:F4}|{world.TechLevel:F6}|{world.ExternalSector:F4}|{world.Ledger.Count}|{world.Government.Treasury:F4}#{residents}#{businesses}#{cartels}#{resources}";
    }

    [Fact]
    public void TwoIdenticalWorlds_EvolveIdentically()
    {
        var (w1, e1) = CreateDeterministicPair();
        var (w2, e2) = CreateDeterministicPair();

        e1.Tick(w1, TickCount);
        e2.Tick(w2, TickCount);

        Assert.Equal(Fingerprint(w1), Fingerprint(w2));
    }

    [Fact]
    public void MoneyInvariant_HoldsOnEveryTick()
    {
        var (world, engine) = CreateDeterministicPair();
        var supplyBefore = world.TotalMoneySupply;

        for (var t = 0; t < TickCount; t++)
        {
            engine.Tick(world);

            var supplyAfter = world.TotalMoneySupply;
            var actualDelta = supplyAfter - supplyBefore;
            var expectedDelta = VirtualDeltaForTick(world, world.Tick);

            // Decimal-арифметика систем (деления/умножения) оставляет остатки ~1e-24;
            // инвариант держится с точностью 1e-6 — это ниже центы, что для модели достаточно.
            Assert.True(Math.Abs(expectedDelta - actualDelta) <= 0.000001m,
                $"Нарушен инвариант денежной массы на тике {world.Tick}: " +
                $"фактическая дельта={actualDelta}, ожидаемая={expectedDelta}");
            supplyBefore = supplyAfter;
        }
    }

    /// <summary>Дельта денежной массы, объяснимая виртуальными аккаунтами (emission/burned/initial) за тик.</summary>
    private static decimal VirtualDeltaForTick(World world, int tick)
    {
        decimal sum = 0m;
        var entries = world.Ledger.Entries;
        for (var i = entries.Count - 1; i >= 0; i--)
        {
            var e = entries[i];
            if (e.Tick < tick) break;
            if (e.Tick > tick) continue;
            if (AccountIds.IsVirtualSource(e.From)) sum += e.Amount;
            if (AccountIds.IsVirtualSink(e.To)) sum -= e.Amount;
        }
        return sum;
    }
}