using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Money;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>Юнит-тесты World.Transfer — единой точки движения денег.</summary>
public sealed class WorldTransferTests
{
    private static World CreateWorld()
    {
        var world = new World();
        world.Residents.Add(new Resident { Id = 1, Money = 100m });
        world.Businesses.Add(new Business { Id = 1, OwnerId = 1, Cash = 50m });
        return world;
    }

    [Fact]
    public void Transfer_MovesMoney_AndRecordsLedgerEntry()
    {
        var world = CreateWorld();

        var actual = world.Transfer(AccountIds.Resident(1), AccountIds.Business(1),
            30m, MoneyReason.Gift, "Test");

        Assert.Equal(30m, actual);
        Assert.Equal(70m, world.GetResident(1)!.Money);
        Assert.Equal(80m, world.GetBusiness(1)!.Cash);

        var entry = Assert.Single(world.Ledger.Entries);
        Assert.Equal(AccountIds.Resident(1), entry.From);
        Assert.Equal(AccountIds.Business(1), entry.To);
        Assert.Equal(30m, entry.Amount);
        Assert.Equal(MoneyReason.Gift, entry.Reason);
        Assert.Equal("Test", entry.SourceSystem);
        Assert.Equal(world.Tick, entry.Tick);
    }

    [Fact]
    public void Transfer_ClampsToSourceBalance()
    {
        var world = CreateWorld();

        var actual = world.Transfer(AccountIds.Resident(1), AccountIds.Business(1),
            500m, MoneyReason.Gift, "Test");

        Assert.Equal(100m, actual);
        Assert.Equal(0m, world.GetResident(1)!.Money);
        Assert.Equal(150m, world.GetBusiness(1)!.Cash);
        Assert.Equal(100m, world.Ledger.Entries[0].Amount);
    }

    [Fact]
    public void Transfer_NonPositiveAmount_IsNoOp()
    {
        var world = CreateWorld();

        Assert.Equal(0m, world.Transfer("res:1", "biz:1", 0m, MoneyReason.Gift, "Test"));
        Assert.Equal(0m, world.Transfer("res:1", "biz:1", -5m, MoneyReason.Gift, "Test"));
        Assert.Empty(world.Ledger.Entries);
        Assert.Equal(100m, world.GetResident(1)!.Money);
    }

    [Fact]
    public void Transfer_SameAccount_IsNoOp()
    {
        var world = CreateWorld();

        Assert.Equal(0m, world.Transfer("res:1", "res:1", 10m, MoneyReason.Gift, "Test"));
        Assert.Empty(world.Ledger.Entries);
    }

    [Fact]
    public void Transfer_UnknownAccount_Throws()
    {
        var world = CreateWorld();

        Assert.Throws<InvalidOperationException>(
            () => world.Transfer("res:999", "biz:1", 10m, MoneyReason.Gift, "Test"));
        Assert.Throws<InvalidOperationException>(
            () => world.Transfer("res:1", "biz:999", 10m, MoneyReason.Gift, "Test"));
    }

    [Fact]
    public void VirtualSource_Emission_CreatesMoney()
    {
        var world = CreateWorld();
        var before = world.TotalMoneySupply;

        var actual = world.Transfer(AccountIds.Emission, AccountIds.Resident(1),
            25m, MoneyReason.InitialMoney, "Test");

        Assert.Equal(25m, actual);
        Assert.Equal(before + 25m, world.TotalMoneySupply);
    }

    [Fact]
    public void VirtualSink_Burned_DestroysMoney()
    {
        var world = CreateWorld();
        var before = world.TotalMoneySupply;

        var actual = world.Transfer(AccountIds.Resident(1), AccountIds.Burned,
            25m, MoneyReason.Gift, "Test");

        Assert.Equal(25m, actual);
        Assert.Equal(before - 25m, world.TotalMoneySupply);
    }

    [Fact]
    public void Transfer_ToResident_AccumulatesIncomeThisTick()
    {
        var world = CreateWorld();

        world.Transfer(AccountIds.Business(1), AccountIds.Resident(1),
            10m, MoneyReason.Wage, "Test");
        Assert.Equal(10m, world.GetResident(1)!.IncomeThisTick);

        // InitialMoney — не доход.
        world.Transfer(AccountIds.Emission, AccountIds.Resident(1),
            5m, MoneyReason.InitialMoney, "Test");
        Assert.Equal(10m, world.GetResident(1)!.IncomeThisTick);
    }

    [Fact]
    public void Transfer_PreservesMoneySupply_WhenNoVirtualAccounts()
    {
        var world = CreateWorld();
        var before = world.TotalMoneySupply;

        world.Transfer("res:1", "biz:1", 30m, MoneyReason.Wage, "Test");
        world.Transfer("biz:1", AccountIds.Government, 10m, MoneyReason.PropertyTax, "Test");
        world.Transfer(AccountIds.Government, "res:1", 5m, MoneyReason.Subsidy, "Test");

        Assert.Equal(before, world.TotalMoneySupply);
    }

    [Fact]
    public void Transfer_FromEmptyAccount_ReturnsZero()
    {
        var world = CreateWorld();
        var poor = new Business { Id = 2, OwnerId = 1, Cash = 0m };
        world.Businesses.Add(poor);

        var actual = world.Transfer(AccountIds.Business(2), AccountIds.Resident(1),
            10m, MoneyReason.Wage, "Test");

        Assert.Equal(0m, actual);
        Assert.Equal(100m, world.GetResident(1)!.Money);
        Assert.Empty(world.Ledger.Entries);
    }
}