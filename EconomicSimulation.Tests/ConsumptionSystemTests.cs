using EconomicSimulation.Application.Simulation.Systems;
using EconomicSimulation.Domain;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>Юнит-тесты ConsumptionSystem: покупки, рация, налог, стаггеринг.</summary>
public sealed class ConsumptionSystemTests
{
    private static World CreateConsumptionWorld(params decimal[] residentMoney)
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food",
            Name = "Food",
            Type = ResourceType.Renewable,
            BasePrice = 10m,
            IsBasicConsumptionGood = true,
            ConsumptionPeriodTicks = 1
        });
        for (var i = 0; i < residentMoney.Length; i++)
            world.Residents.Add(new Resident { Id = i + 1, Money = residentMoney[i] });
        var biz = new Business { Id = 1, OwnerId = 1, ProducesResourceId = "food", SellingPrice = 10m };
        biz.Inventory["food"] = 10;
        world.Businesses.Add(biz);
        return world;
    }

    [Fact]
    public void Consumption_BuysDesiredUnits()
    {
        var world = CreateConsumptionWorld(100m);
        world.Government.TaxRates["ConsumptionTax"] = 0.0;
        var supplyBefore = world.TotalMoneySupply;

        new ConsumptionSystem().Run(world);

        Assert.Equal(90m, world.GetResident(1)!.Money);     // 100 − 1 × 10
        Assert.Equal(10m, world.GetBusiness(1)!.Cash);
        Assert.Equal(9.0, world.GetBusiness(1)!.Inventory["food"]);
        Assert.Equal(supplyBefore, world.TotalMoneySupply);
        Assert.Equal(1, world.Ledger.Count);
    }

    [Fact]
    public void Consumption_SendsTaxToGovernment()
    {
        var world = CreateConsumptionWorld(100m);
        world.Government.TaxRates["ConsumptionTax"] = 0.2;

        new ConsumptionSystem().Run(world);

        Assert.Equal(88m, world.GetResident(1)!.Money);     // 100 − 10 − 2
        Assert.Equal(10m, world.GetBusiness(1)!.Cash);
        Assert.Equal(2m, world.Government.Treasury);
        Assert.Equal(9.0, world.GetBusiness(1)!.Inventory["food"]);
        Assert.Equal(100m, world.TotalMoneySupply);
        Assert.Equal(2, world.Ledger.Count);                 // покупка + налог
    }

    [Fact]
    public void Consumption_RationsWhenSupplyBelowDemand()
    {
        var world = CreateConsumptionWorld(100m, 100m);
        world.Government.TaxRates["ConsumptionTax"] = 0.0;
        world.GetBusiness(1)!.Inventory["food"] = 1;         // спрос 2 > предложение 1

        new ConsumptionSystem().Run(world);

        Assert.Equal(0.0, world.GetBusiness(1)!.Inventory["food"]);
        Assert.Equal(95m, world.GetResident(1)!.Money);      // каждый купил 0.5 × 10
        Assert.Equal(95m, world.GetResident(2)!.Money);
        Assert.Equal(10m, world.GetBusiness(1)!.Cash);
        Assert.Equal(200m, world.TotalMoneySupply);
    }

    [Fact]
    public void Consumption_PoorResidentBuysWhatHeCanAfford()
    {
        var world = CreateConsumptionWorld(5m);
        world.Government.TaxRates["ConsumptionTax"] = 0.0;

        new ConsumptionSystem().Run(world);

        Assert.Equal(0m, world.GetResident(1)!.Money);
        Assert.Equal(5m, world.GetBusiness(1)!.Cash);
        Assert.Equal(9.5, world.GetBusiness(1)!.Inventory["food"]);
    }

    [Fact]
    public void Consumption_PeriodTicks_DeterminesWhoBuys()
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food",
            Name = "Food",
            Type = ResourceType.Renewable,
            BasePrice = 10m,
            IsBasicConsumptionGood = true,
            ConsumptionPeriodTicks = 5
        });
        world.Residents.Add(new Resident { Id = 1, Money = 100m });
        world.Residents.Add(new Resident { Id = 4, Money = 100m });
        var biz = new Business { Id = 1, OwnerId = 1, ProducesResourceId = "food", SellingPrice = 10m };
        biz.Inventory["food"] = 10;
        world.Businesses.Add(biz);
        world.Government.TaxRates["ConsumptionTax"] = 0.0;

        new ConsumptionSystem().Run(world);                  // Tick=0: (0+1)%5≠0, (0+4)%5≠0 — никто не покупает
        Assert.Empty(world.Ledger.Entries);

        world.Tick = 4;                                      // (4+1)%5=0 — покупает житель 1
        new ConsumptionSystem().Run(world);
        Assert.Equal(90m, world.GetResident(1)!.Money);
        Assert.Equal(100m, world.GetResident(4)!.Money);
    }

    [Fact]
    public void Consumption_NoProducer_NoPurchase()
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food",
            Name = "Food",
            Type = ResourceType.Renewable,
            BasePrice = 10m,
            IsBasicConsumptionGood = true,
            ConsumptionPeriodTicks = 1
        });
        world.Residents.Add(new Resident { Id = 1, Money = 100m });

        new ConsumptionSystem().Run(world);

        Assert.Equal(100m, world.GetResident(1)!.Money);
        Assert.Empty(world.Ledger.Entries);
    }
}