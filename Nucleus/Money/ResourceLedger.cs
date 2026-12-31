namespace EconomicSimulation.Nucleus.Money;

public sealed class ResourceLedger
{
    private readonly List<ResourceLedgerEntry> _entries = new();
    private Action<ResourceLedgerEntry>? _writer;

    public IReadOnlyList<ResourceLedgerEntry> Entries => _entries;
    public int Count => _entries.Count;

    public void AttachWriter(Action<ResourceLedgerEntry> writer) => _writer = writer;

    public void Record(ResourceLedgerEntry entry)
    {
        _entries.Add(entry);
        _writer?.Invoke(entry);
    }

    public void Clear() => _entries.Clear();
}