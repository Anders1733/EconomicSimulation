using EconomicSimulation.Nucleus.Money;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>Юнит-тесты журнала денежных переводов.</summary>
public sealed class MoneyLedgerTests
{
    private static LedgerEntry Entry(int tick, string from, string to, decimal amount) =>
        new(tick, from, to, amount, MoneyReason.Gift, "Test");

    [Fact]
    public void Record_AppendsInOrder()
    {
        var ledger = new MoneyLedger();
        ledger.Record(Entry(1, "res:1", "biz:1", 10m));
        ledger.Record(Entry(2, "biz:1", "res:1", 5m));

        Assert.Equal(2, ledger.Count);
        Assert.Equal(1, ledger.Entries[0].Tick);
        Assert.Equal(2, ledger.Entries[1].Tick);
    }

    [Fact]
    public void Clear_EmptiesLedger()
    {
        var ledger = new MoneyLedger();
        ledger.Record(Entry(1, "res:1", "biz:1", 10m));
        ledger.Record(Entry(2, "biz:1", "res:1", 5m));

        ledger.Clear();

        Assert.Equal(0, ledger.Count);
        Assert.Empty(ledger.Entries);
    }

    [Fact]
    public void AttachWriter_ReceivesEveryEntry()
    {
        var ledger = new MoneyLedger();
        var seen = new List<LedgerEntry>();
        ledger.AttachWriter(e => seen.Add(e));

        ledger.Record(Entry(1, "res:1", "biz:1", 10m));
        ledger.Record(Entry(2, "biz:1", "res:1", 5m));

        Assert.Equal(2, seen.Count);
        Assert.Equal(seen[0], ledger.Entries[0]);
        Assert.Equal(seen[1], ledger.Entries[1]);
    }
}