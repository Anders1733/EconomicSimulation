using EconomicSimulation.Application.Simulation.Systems;
using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Money;
using EconomicSimulation.Infrastructure.Names;
using Microsoft.Extensions.Logging;

namespace EconomicSimulation.Application.Simulation;

public sealed class SimulationEngine
{
    private readonly List<IWorldSystem> _systems;
    private readonly ILogger<SimulationEngine>? _logger;

    /// <summary>Недавние нарушения денежного инварианта (surfacing в UI через /api/debug/warnings).
    /// В проде запись идёт под блокировкой SimulationHost; в тестах — эксклюзивный доступ.</summary>
    private readonly List<string> _recentWarnings = new();
    private const int MaxRecentWarnings = 50;

    public IReadOnlyList<string> RecentWarnings => _recentWarnings;

    public SimulationEngine(NameGenerator? names = null, ILogger<SimulationEngine>? logger = null)
    {
        _logger = logger;
        _systems = new List<IWorldSystem>
        {
            new ResourceRegenerationSystem(),
            new PriceControlSystem(),
            new SubsidySystem(),
            new BusinessInputSystem(),
            new ProductionSystem(),
            new ConsumptionSystem(),
            new GovContractsSystem(),
            new MarketPriceSystem(),
            new OwnerFundingSystem(),
            new WageSystem(),
            new BusinessAccountingSystem(),
            new TaxSystem(),
            new JobMarketSystem(),
            new BusinessDecisionSystem(),
            new QualitySystem(),
            new ReproductionSystem(names)
        };
    }

    public void Tick(World world)
    {
        world.Tick++;
        var msBefore = world.TotalMoneySupply;

        foreach (var system in _systems)
            system.Run(world);

        var msAfter = world.TotalMoneySupply;
        CheckMoneyInvariant(world, msBefore, msAfter);
    }

    public void Tick(World world, int count)
    {
        for (var i = 0; i < count; i++) Tick(world);
    }

    /// <summary>
    /// Допуск сравнения в инварианте: decimal-арифметика систем оставляет
    /// остатки ~1e-24 после делений/умножений — предупреждаем только о реальных утечках.
    /// </summary>
    private const decimal InvariantTolerance = 0.000001m;

    private void CheckMoneyInvariant(World world, decimal before, decimal after)
    {
        var actualDelta = after - before;
        var expectedDelta = ComputeExpectedDelta(world, world.Tick);

        if (Math.Abs(actualDelta - expectedDelta) <= InvariantTolerance) return;

        _logger?.LogWarning(
            "Money invariant violated at tick {Tick}: actual MS delta {Actual}, expected {Expected}, money supply {Supply}",
            world.Tick, actualDelta, expectedDelta, after);

        _recentWarnings.Add(
            $"Тик {world.Tick}: Δ денежной массы факт={actualDelta:F2}, ожидание={expectedDelta:F2}, MS={after:F2}");
        if (_recentWarnings.Count > MaxRecentWarnings)
            _recentWarnings.RemoveAt(0);
    }

    private static decimal ComputeExpectedDelta(World world, int tick)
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