namespace EconomicSimulation.Application.Simulation;

/// <summary>
/// Точка аналитической истории: метрики мира на конкретном тике.
/// </summary>
public sealed record HistoryPoint
{
    public int Tick { get; init; }
    public decimal MoneySupply { get; init; }
    public double UnemploymentRate { get; init; }
    public double Gini { get; init; }
    public double PriceLevel { get; init; }

    /// <summary>Средние цены продажи по ресурсам (id → цена); только ресурсы с производителями.</summary>
    public IReadOnlyDictionary<string, double> Prices { get; init; } = new Dictionary<string, double>();

    /// <summary>Балансы бизнесов (businessId → cash) — для графиков баланса каждого бизнеса.</summary>
    public IReadOnlyDictionary<int, decimal> BusinessCash { get; init; } = new Dictionary<int, decimal>();
}

/// <summary>
/// Кольцевой буфер аналитической истории (ограничен: старые точки вытесняются).
/// Сессия-скоуп: в БД не сохраняется, сбрасывается при пересборке/загрузке мира.
/// Вызовы идут под блокировкой SimulationHost — внутренняя синхронизация не нужна.
/// </summary>
public sealed class AnalyticsHistory
{
    private readonly HistoryPoint[] _buffer;
    private int _start;
    private int _count;

    public AnalyticsHistory(int capacity)
    {
        _buffer = new HistoryPoint[Math.Max(1, capacity)];
    }

    public int Capacity => _buffer.Length;
    public int Count => _count;

    public void Add(HistoryPoint point)
    {
        var write = (_start + _count) % _buffer.Length;
        _buffer[write] = point;
        if (_count < _buffer.Length) _count++;
        else _start = (_start + 1) % _buffer.Length;
    }

    /// <summary>Точки в хронологическом порядке (от старых к новым).</summary>
    public IEnumerable<HistoryPoint> Points()
    {
        for (var i = 0; i < _count; i++)
            yield return _buffer[(_start + i) % _buffer.Length];
    }

    public void Reset()
    {
        _start = 0;
        _count = 0;
    }
}