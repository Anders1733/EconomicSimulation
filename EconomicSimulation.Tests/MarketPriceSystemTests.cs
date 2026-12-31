using EconomicSimulation.Nucleus.Engine.Systems;
using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>Юнит-тесты MarketPriceSystem: цена реагирует на спрос/предложение.</summary>
public sealed class MarketPriceSystemTests
{
    private static World CreateWorld(decimal basePrice, double stock, int residents, decimal sellingPrice)
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food",
            Name = "Food",
            Type = ResourceType.Renewable,
            BasePrice = basePrice,
            IsBasicConsumptionGood = true,
            ConsumptionPeriodTicks = 1
        });
        for (var i = 0; i < residents; i++)
            world.Residents.Add(new Resident { Id = i + 1, Money = 100m });
        var biz = new Business { Id = 1, OwnerId = 1, ProducesResourceId = "food", SellingPrice = sellingPrice };
        biz.Inventory["food"] = stock;
        world.Businesses.Add(biz);
        return world;
    }

    [Fact]
    public void Shortage_RaisesPrice()
    {
        // Спрос 10 > предложение 1 — дефицит.
        var world = CreateWorld(basePrice: 10m, stock: 1, residents: 10, sellingPrice: 10m);
        var supplyBefore = world.TotalMoneySupply;

        new MarketPriceSystem().Run(world);

        Assert.True(world.GetBusiness(1)!.SellingPrice > 10m);
        Assert.True(world.GetBusiness(1)!.SellingPrice <= 10m * (decimal)EconomyConstants.PriceBandMaxFactor);
        Assert.Equal(supplyBefore, world.TotalMoneySupply); // цена не двигает деньги
    }

    [Fact]
    public void Surplus_LowersPrice()
    {
        // Спрос 2 < предложение 100 — профицит.
        var world = CreateWorld(basePrice: 10m, stock: 100, residents: 2, sellingPrice: 10m);

        new MarketPriceSystem().Run(world);

        Assert.True(world.GetBusiness(1)!.SellingPrice < 10m);
        Assert.True(world.GetBusiness(1)!.SellingPrice >= 10m * (decimal)EconomyConstants.PriceBandMinFactor);
    }

    [Fact]
    public void Equilibrium_KeepsPrice()
    {
        // Спрос 10 == предложение 10.
        var world = CreateWorld(basePrice: 10m, stock: 10, residents: 10, sellingPrice: 10m);

        new MarketPriceSystem().Run(world);

        Assert.Equal(10m, world.GetBusiness(1)!.SellingPrice);
    }

    [Fact]
    public void Price_StaysWithinBand()
    {
        // Экстремальный дефицит, много тиков — цена упирается в потолок коридора и не растёт дальше.
        var world = CreateWorld(basePrice: 10m, stock: 0, residents: 50, sellingPrice: 10m);

        for (var i = 0; i < 50; i++)
            new MarketPriceSystem().Run(world);

        Assert.Equal(10m * (decimal)EconomyConstants.PriceBandMaxFactor, world.GetBusiness(1)!.SellingPrice);
    }

    [Fact]
    public void CartelMember_KeepsCartelPrice()
    {
        // Участники картеля держат свою цену — рыночная корректировка их не трогает.
        var world = CreateWorld(basePrice: 10m, stock: 0, residents: 10, sellingPrice: 25m);
        world.GetBusiness(1)!.CartelId = 1;

        new MarketPriceSystem().Run(world);

        Assert.Equal(25m, world.GetBusiness(1)!.SellingPrice);
    }

    [Fact]
    public void GovernmentCeiling_CapsMarketPrice()
    {
        // Дефицит тянет цену вверх, но потолок государства важнее рынка.
        var world = CreateWorld(basePrice: 10m, stock: 0, residents: 50, sellingPrice: 10m);
        world.Government.ResourcePriceCeiling["food"] = 11m;

        new MarketPriceSystem().Run(world);

        Assert.Equal(11m, world.GetBusiness(1)!.SellingPrice);
    }

    [Fact]
    public void GovernmentFloor_LiftsMarketPrice()
    {
        // Профицит тянет цену вниз, но пол государства важнее рынка.
        var world = CreateWorld(basePrice: 10m, stock: 100, residents: 1, sellingPrice: 10m);
        world.Government.ResourcePriceFloor["food"] = 9m;

        new MarketPriceSystem().Run(world);

        Assert.Equal(9m, world.GetBusiness(1)!.SellingPrice);
    }

    [Fact]
    public void NoDemand_LowersPriceOneStep()
    {
        // Ресурс никто не покупает (не базовое благо, ингредиентом не используется) — цена вниз на один шаг.
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "wood",
            Name = "Wood",
            Type = ResourceType.Renewable,
            BasePrice = 5m
        });
        var biz = new Business { Id = 1, OwnerId = 1, ProducesResourceId = "wood", SellingPrice = 5m };
        biz.Inventory["wood"] = 100;
        world.Businesses.Add(biz);

        new MarketPriceSystem().Run(world);

        // Цена ушла на один шаг вниз, но осталась в коридоре рынка.
        var price = world.GetBusiness(1)!.SellingPrice;
        Assert.True(price < 5m);
        Assert.True(price >= 5m * (decimal)EconomyConstants.PriceBandMinFactor);
    }

    [Fact]
    public void InputResourceDemand_DrivenByBusinesses()
    {
        // Доски: спрос = потребность бизнес-производителя мебели в wood-ингредиентах.
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "wood", Name = "Wood", Type = ResourceType.Renewable, BasePrice = 5m, OutputPerWorker = 10.0
        });
        world.Resources.Add(new ResourceDefinition
        {
            Id = "boards", Name = "Boards", Type = ResourceType.Renewable, BasePrice = 12m,
            OutputPerWorker = 8.0,
            Inputs = new[] { new RecipeInput("wood", 2.0) }
        });

        var woodBiz = new Business { Id = 1, OwnerId = 1, ProducesResourceId = "wood", SellingPrice = 5m };
        world.Businesses.Add(woodBiz);

        // Работник для доски — иначе FilledJobs пуст и спроса на wood не будет.
        world.Residents.Add(new Resident { Id = 1, Money = 100m });

        var boardsBiz = new Business { Id = 2, OwnerId = 1, ProducesResourceId = "boards", SellingPrice = 12m };
        boardsBiz.Inventory["boards"] = 5; // склад есть, но downstream-спроса нет → цена пойдёт вниз
        boardsBiz.Jobs.Add(new Job { Id = 1, BusinessId = 2, WorkerId = 1, Salary = 0m, IsOwnerJob = false });
        // WorkEfficiency/DefectRate — производные от Attentiveness/Education; при дефолтах
        // (0.5/0.5) эффективность > 0, этого достаточно для расчёта спроса.
        world.Businesses.Add(boardsBiz);

        new MarketPriceSystem().Run(world);

        // Спрос на wood = 8 * 1 * 2 = 16 > склад 0 → цена древесины растёт.
        Assert.True(world.GetBusiness(1)!.SellingPrice > 5m);
        // Мебель никто не потребляет (не базовое благо, downstream-ингредиентов нет) — цена падает.
        Assert.True(world.GetBusiness(2)!.SellingPrice < 12m);
    }
}