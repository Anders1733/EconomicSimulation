using EconomicSimulation.Nucleus.Money;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>
/// Интеграционные тесты персистентности журнала денежных переводов:
/// бюджет государства в UI должен переживать перезапуск приложения.
/// </summary>
public sealed class LedgerPersistenceTests : RepositoryTestBase
{
    [Fact]
    public void Ledger_IsPersisted_AndRestoredOnLoad()
    {
        var world = CreateSampleWorld();
        world.Ledger.Record(new LedgerEntry(1, "res:1", "biz:1", 50m, MoneyReason.Gift, "Test"));
        world.Ledger.Record(new LedgerEntry(2, AccountIds.Government, "res:2", 7m, MoneyReason.Subsidy, "Test"));
        Repo.Save(world);

        var loaded = Repo.Load();
        Assert.NotNull(loaded);
        Assert.Equal(2, loaded!.Ledger.Count);
        Assert.Equal("res:1", loaded.Ledger.Entries[0].From);
        Assert.Equal(50m, loaded.Ledger.Entries[0].Amount);
        Assert.Equal("Subsidy", loaded.Ledger.Entries[1].Reason);
        Assert.Equal("Test", loaded.Ledger.Entries[1].SourceSystem);
    }

    [Fact]
    public void RepeatedSave_DoesNotDuplicateLedgerEntries()
    {
        var world = CreateSampleWorld();
        world.Ledger.Record(new LedgerEntry(1, "res:1", "biz:1", 50m, MoneyReason.Gift, "Test"));
        Repo.Save(world);
        Repo.Save(world);
        Repo.Save(world);

        var loaded = Repo.Load();
        Assert.NotNull(loaded);
        Assert.Equal(1, loaded!.Ledger.Count);
    }

    [Fact]
    public void NewEntries_AreAppendedIncrementally()
    {
        var world = CreateSampleWorld();
        world.Ledger.Record(new LedgerEntry(1, "res:1", "biz:1", 50m, MoneyReason.Gift, "Test"));
        Repo.Save(world);

        world.Ledger.Record(new LedgerEntry(2, AccountIds.Government, "res:2", 7m, MoneyReason.Subsidy, "Test"));
        Repo.Save(world);

        var loaded = Repo.Load();
        Assert.NotNull(loaded);
        Assert.Equal(2, loaded!.Ledger.Count);
        Assert.Equal(1, loaded.Ledger.Entries[0].Tick);
        Assert.Equal(2, loaded.Ledger.Entries[1].Tick);
    }

    [Fact]
    public void ClearedLedger_IsRewrittenOnSave()
    {
        var world = CreateSampleWorld();
        world.Ledger.Record(new LedgerEntry(1, "res:1", "biz:1", 50m, MoneyReason.Gift, "Test"));
        Repo.Save(world);

        world.Ledger.Clear();
        Repo.Save(world);

        var loaded = Repo.Load();
        Assert.NotNull(loaded);
        Assert.Equal(0, loaded!.Ledger.Count);
    }
}