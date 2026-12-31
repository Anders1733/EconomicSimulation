using EconomicSimulation.Nucleus.Engine.Systems;
using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Money;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>
/// Юнит-тесты механики мирового запаса ресурсов:
/// регенерация (ResourceRegenerationSystem) и добыча с истощением (ProductionSystem).
/// </summary>
public sealed class ResourceStockTests
{
    private static World CreateWorld(double stock, double regenerationRate)
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food",
            Name = "Food",
            Type = ResourceType.Renewable,
            BasePrice = 10m,
            AvailableSupply = stock,
            RegenerationRate = regenerationRate,
            IsBasicConsumptionGood = true,
            ConsumptionPeriodTicks = 1,
            OutputPerWorker = 5.0,
            Inputs = Array.Empty<RecipeInput>()
        });
        return world;
    }

    private static Business AddFoodBusiness(World world)
    {
        var resident = new Resident { Id = 1, Money = 100m };
        world.Residents.Add(resident);
        var biz = new Business { Id = 1, OwnerId = 1, ProducesResourceId = "food", SellingPrice = 10m };
        biz.Jobs.Add(new Job { Id = 1, BusinessId = 1, WorkerId = 1, Salary = 5m, IsOwnerJob = false });
        world.Businesses.Add(biz);
        return biz;
    }

    [Fact]
    public void Regeneration_GrowsStockOfExtractionResource()
    {
        var world = CreateWorld(stock: 10, regenerationRate: 3);

        new ResourceRegenerationSystem().Run(world);

        Assert.Equal(13.0, world.GetResource("food")!.AvailableSupply);
    }

    [Fact]
    public void Regeneration_SkipsZeroRate()
    {
        var world = CreateWorld(stock: 10, regenerationRate: 0);   // например, железо

        new ResourceRegenerationSystem().Run(world);

        Assert.Equal(10.0, world.GetResource("food")!.AvailableSupply);
    }

    [Fact]
    public void Regeneration_SkipsRecipeResource()
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "boards", Name = "Boards", Type = ResourceType.Renewable,
            BasePrice = 12m, AvailableSupply = 7, RegenerationRate = 5,
            OutputPerWorker = 8, Inputs = new[] { new RecipeInput("wood", 2.0) }
        });

        new ResourceRegenerationSystem().Run(world);

        Assert.Equal(7.0, world.GetResource("boards")!.AvailableSupply);   // ресурс с рецептом — запас не регенерирует
    }

    [Fact]
    public void Production_ExtractsFromStockAndJournals()
    {
        var world = CreateWorld(stock: 100, regenerationRate: 0);
        var biz = AddFoodBusiness(world);
        var resident = world.GetResident(1)!;
        var expectedOutput = 5.0 * resident.WorkEfficiency * (1.0 - resident.DefectRate);

        new ProductionSystem().Run(world);

        var res = world.GetResource("food")!;
        Assert.Equal(100.0 - expectedOutput, res.AvailableSupply, 9);
        Assert.Equal(expectedOutput, biz.Inventory["food"], 9);

        var extraction = world.ResourceLedger.Entries.First(e => e.Reason == ResourceReason.Extraction);
        Assert.Equal(-expectedOutput, extraction.Delta, 9);
        Assert.Equal(1, extraction.BusinessId);
        Assert.Contains(world.ResourceLedger.Entries, e => e.Reason == ResourceReason.Production);
    }

    [Fact]
    public void Production_StockGatesOutput()
    {
        var world = CreateWorld(stock: 1, regenerationRate: 0);   // запас меньше потенциального выхода
        var biz = AddFoodBusiness(world);

        new ProductionSystem().Run(world);

        var res = world.GetResource("food")!;
        Assert.Equal(0.0, res.AvailableSupply, 9);
        Assert.Equal(1.0, biz.Inventory["food"], 9);   // произведено ровно столько, сколько позволил запас
    }

    [Fact]
    public void Production_ExhaustedStock_StopsProduction()
    {
        var world = CreateWorld(stock: 0, regenerationRate: 0);
        var biz = AddFoodBusiness(world);

        new ProductionSystem().Run(world);

        Assert.Equal(0.0, biz.Inventory.GetValueOrDefault("food"));
        Assert.Empty(world.ResourceLedger.Entries);
    }

    [Fact]
    public void Production_RecipeResource_IgnoresWorldStock()
    {
        // Доски: запас 0, но у бизнес есть древесина на складе — производство идёт как обычно.
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "wood", Name = "Wood", Type = ResourceType.Renewable, BasePrice = 5m, OutputPerWorker = 10
        });
        world.Resources.Add(new ResourceDefinition
        {
            Id = "boards", Name = "Boards", Type = ResourceType.Renewable, BasePrice = 12m,
            AvailableSupply = 0, OutputPerWorker = 8,
            Inputs = new[] { new RecipeInput("wood", 2.0) }
        });
        var resident = new Resident { Id = 1, Money = 100m };
        world.Residents.Add(resident);
        var biz = new Business { Id = 1, OwnerId = 1, ProducesResourceId = "boards", SellingPrice = 12m };
        biz.Inventory["wood"] = 100;
        biz.Jobs.Add(new Job { Id = 1, BusinessId = 1, WorkerId = 1, Salary = 5m, IsOwnerJob = false });
        world.Businesses.Add(biz);

        new ProductionSystem().Run(world);

        var expectedOutput = 8.0 * resident.WorkEfficiency * (1.0 - resident.DefectRate);
        Assert.Equal(expectedOutput, biz.Inventory["boards"], 9);
        Assert.Equal(0.0, world.GetResource("boards")!.AvailableSupply);   // запас не тронут
        Assert.DoesNotContain(world.ResourceLedger.Entries, e => e.Reason == ResourceReason.Extraction);
    }
}