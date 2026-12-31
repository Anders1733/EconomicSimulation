using EconomicSimulation.Application.Simulation.Systems;
using EconomicSimulation.Domain;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>Юнит-тесты TaxSystem.</summary>
public sealed class TaxSystemTests
{
    [Fact]
    public void Tax_FlowToTreasury()
    {
        var world = new World();
        world.Residents.Add(new Resident { Id = 1, Money = 100m });
        world.Residents.Add(new Resident { Id = 2, Money = 100m });
        world.Government.UtilityFeePerResident = 2m;
        world.Government.PerCapitaTaxPerResident = 3m;

        new TaxSystem().Run(world);

        Assert.Equal(10m, world.Government.Treasury);       // (2 + 3) * 2 жителей
        Assert.Equal(95m, world.GetResident(1)!.Money);
        Assert.Equal(95m, world.GetResident(2)!.Money);
        Assert.Equal(200m, world.TotalMoneySupply);         // налог перекладывает деньги, а не создаёт/гасит
        Assert.Equal(4, world.Ledger.Count);                 // 2 вида налога × 2 жителя
    }

    [Fact]
    public void Tax_ClampsWhenResidentCannotPay()
    {
        var world = new World();
        world.Residents.Add(new Resident { Id = 1, Money = 1m });
        world.Government.UtilityFeePerResident = 10m;
        world.Government.PerCapitaTaxPerResident = 0m;

        new TaxSystem().Run(world);

        Assert.Equal(1m, world.Government.Treasury);        // списалось только то, что было
        Assert.Equal(0m, world.GetResident(1)!.Money);
        Assert.Equal(1m, world.TotalMoneySupply);
    }

    [Fact]
    public void Tax_ZeroFees_NoTransfers()
    {
        var world = new World();
        world.Residents.Add(new Resident { Id = 1, Money = 100m });
        world.Government.UtilityFeePerResident = 0m;
        world.Government.PerCapitaTaxPerResident = 0m;

        new TaxSystem().Run(world);

        Assert.Equal(100m, world.GetResident(1)!.Money);
        Assert.Equal(0m, world.Government.Treasury);
        Assert.Empty(world.Ledger.Entries);
    }
}