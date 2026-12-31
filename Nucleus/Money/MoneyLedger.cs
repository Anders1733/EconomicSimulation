namespace EconomicSimulation.Nucleus.Money;

/// <summary>
/// Журнал всех денежных переводов. Не персистится — живёт в памяти
/// как инструмент отладки и сверки инварианта.
/// </summary>
public sealed class MoneyLedger
{
    private readonly List<LedgerEntry> _entries = new();
    private Action<LedgerEntry>? _writer;

    public IReadOnlyList<LedgerEntry> Entries => _entries;
    public int Count => _entries.Count;

    /// <summary>Опциональный «писатель» — например, для дампа в файл.</summary>
    public void AttachWriter(Action<LedgerEntry> writer) => _writer = writer;

    public void Record(LedgerEntry entry)
    {
        _entries.Add(entry);
        _writer?.Invoke(entry);
    }

    public void Clear() => _entries.Clear();
}