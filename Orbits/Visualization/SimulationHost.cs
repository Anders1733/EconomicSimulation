using EconomicSimulation.Nucleus.Setup;
using EconomicSimulation.Nucleus.Engine;
using EconomicSimulation.Nucleus.Observation;
using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Ports;
using Microsoft.Extensions.Logging;

namespace EconomicSimulation.Orbits.Visualization;

/// <summary>
/// Единая точка входа для UI: держит мир, выполняет действия и сериализует снапшоты.
/// Все операции синхронизированы блокировкой — можно спокойно дергать из разных запросов.
/// </summary>
public sealed partial class SimulationHost
{
    private readonly object _lock = new();
    private readonly IWorldRepository _repo;
    private readonly IWorldRepository _slotRepo;
    private readonly SimulationEngine _engine;
    private readonly INameSource _names;
    private readonly SimulationBuilder _builder;
    private SimulationOptions _settings;
    private World _world;
    private readonly AnalyticsHistory _history = new(1000);   // кольцевой буфер метрик по тикам

    /// <summary>
    /// Орбиты подключаются к ядру извне (композиционный корень — Program.cs):
    /// SimulationHost (орбита визуализации) знает только порты ядра.
    /// </summary>
    public SimulationHost(IWorldRepository worldRepo, IWorldRepository slotRepo,
                          INameSource names, ILoggerFactory loggerFactory)
    {
        _repo = worldRepo;
        _slotRepo = slotRepo;
        _names = names;
        _engine = new SimulationEngine(_names, loggerFactory.CreateLogger<SimulationEngine>());
        _builder = new SimulationBuilder(_names);
        _settings = LoadSettings();
        var loaded = _repo.Load();
        _world = loaded ?? BuildDefaultWorld();
        if (loaded is not null)
        {
            // Восстанавливаем историю аналитики, чтобы графики пережили перезапуск.
            var points = _repo.LoadHistory(_history.Capacity);
            _history.Reset();
            foreach (var p in points) _history.Add(p);
        }
    }
    // ---------- Действия ----------

    public WorldSnapshot GetSnapshot()
    {
        lock (_lock) return BuildSnapshot(_world);
    }

    public WorldSnapshot Tick(int count)
    {
        lock (_lock)
        {
            var n = Math.Clamp(count, 1, 1000);
            for (var i = 0; i < n; i++)
            {
                _engine.Tick(_world);
                _history.Add(AnalyticsCalculator.BuildHistoryPoint(_world));
            }
            _repo.Save(_world);
            _repo.PersistHistory(_history.Points(), _world.Tick, _history.Capacity);
            return BuildSnapshot(_world);
        }
    }

    public HistoryResponseDto GetHistory()
    {
        lock (_lock)
        {
            return new HistoryResponseDto
            {
                Capacity = _history.Capacity,
                Count = _history.Count,
                Points = _history.Points()
                    .Select(p => new HistoryPointDto
                    {
                        Tick = p.Tick,
                        MoneySupply = p.MoneySupply,
                        UnemploymentRate = p.UnemploymentRate,
                        Gini = p.Gini,
                        PriceLevel = p.PriceLevel,
                        Prices = new Dictionary<string, double>(p.Prices),
                        BusinessCash = new Dictionary<int, decimal>(p.BusinessCash)
                    })
                    .ToList()
            };
        }
    }

    /// <summary>Недавние нарушения денежного инварианта (для UI / отладки).</summary>
    public DebugWarningsDto GetWarnings()
    {
        lock (_lock)
        {
            return new DebugWarningsDto
            {
                Count = _engine.RecentWarnings.Count,
                Messages = _engine.RecentWarnings.ToList()
            };
        }
    }
}
