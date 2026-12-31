using EconomicSimulation.Application.Simulation.Systems;
using EconomicSimulation.Domain;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>Юнит-тесты WageSystem.</summary>
public sealed class WageSystemTests
{
    private static World CreateWageWorld(decimal bizCash)
    {
        var world = new World();
        world.Residents.Add(new Resident { Id = 1 });
        world.Residents.Add(new Resident { Id = 2 });
        var biz = new Business { Id = 1, OwnerId = 1, Cash = bizCash };
        biz.Jobs.Add(new Job { Id = 1, BusinessId = 1, WorkerId = 1, Salary = 0m, IsOwnerJob = true });
        biz.Jobs.Add(new Job { Id = 2, BusinessId = 1, WorkerId = 2, Salary = 10m, IsOwnerJob = false });
        world.Businesses.Add(biz);
        return world;
    }

    [Fact]
    public void Wage_PaysGross_AndAccumulatesMonthlyIncome()
    {
        var world = CreateWageWorld(100m);
        var supplyBefore = world.TotalMoneySupply;

        new WageSystem().Run(world);

        Assert.Equal(10m, world.GetResident(2)!.Money);      // валовая зарплата: подоходный — ежемесячный
        Assert.Equal(0m, world.Government.Treasury);          // удержаний каждый тик больше нет
        Assert.Equal(90m, world.GetBusiness(1)!.Cash);
        Assert.Equal(supplyBefore, world.TotalMoneySupply);
        Assert.False(world.GetBusiness(1)!.WageShortfall);
        Assert.Equal(10m, world.GetResident(2)!.IncomeSinceLastTax);
        Assert.Equal(1, world.Ledger.Count);                  // только зарплата
    }

    [Fact]
    public void Wage_IsProportionalWhenCashInsufficient()
    {
        var world = CreateWageWorld(4m);

        new WageSystem().Run(world);

        Assert.Equal(4m, world.GetResident(2)!.Money);      // 10 * (4/10)
        Assert.Equal(4m, world.GetResident(2)!.IncomeSinceLastTax);
        Assert.Equal(0m, world.GetBusiness(1)!.Cash);
        Assert.True(world.GetBusiness(1)!.WageShortfall);
    }

    [Fact]
    public void OwnerJobSalary_IsNeverPaid()
    {
        var world = new World();
        world.Residents.Add(new Resident { Id = 1 });
        var biz = new Business { Id = 1, OwnerId = 1, Cash = 100m };
        biz.Jobs.Add(new Job { Id = 1, BusinessId = 1, WorkerId = 1, Salary = 50m, IsOwnerJob = true });
        world.Businesses.Add(biz);

        new WageSystem().Run(world);

        Assert.Equal(100m, biz.Cash);
        Assert.Equal(0m, world.GetResident(1)!.Money);
        Assert.Empty(world.Ledger.Entries);
    }

    [Fact]
    public void DanglingWorkerId_IsSkipped()
    {
        var world = new World();
        var biz = new Business { Id = 1, OwnerId = 999, Cash = 100m };
        biz.Jobs.Add(new Job { Id = 1, BusinessId = 1, WorkerId = 888, Salary = 10m, IsOwnerJob = false });
        world.Businesses.Add(biz);

        new WageSystem().Run(world);

        Assert.Equal(100m, biz.Cash);
        Assert.Empty(world.Ledger.Entries);
        Assert.False(biz.WageShortfall);
    }
}