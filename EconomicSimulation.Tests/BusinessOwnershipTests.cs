using EconomicSimulation.Application.Simulation.Systems;
using EconomicSimulation.Domain;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>
/// Юнит-тесты правила владения бизнесами: не более одного бизнеса
/// на тип производства (категорию ресурсов) у одного жителя.
/// </summary>
public sealed class BusinessOwnershipTests
{
    private static World CreateWorld()
    {
        var world = new World();

        // Оба ресурса — базовые блага: у жителей есть спрос, у мира — дефицит
        // (производителей с занятыми работниками нет), значит бизнесы открывать выгодно.
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food", Name = "Food", Type = ResourceType.Renewable,
            BasePrice = 8m, OutputPerWorker = 5.0,
            IsBasicConsumptionGood = true, ConsumptionPeriodTicks = 1
        });
        world.Resources.Add(new ResourceDefinition
        {
            Id = "wood", Name = "Wood", Type = ResourceType.Renewable,
            BasePrice = 5m, OutputPerWorker = 10.0,
            IsBasicConsumptionGood = true, ConsumptionPeriodTicks = 1
        });

        // Сборы в ноль — расчёт прибыли детерминирован.
        world.Government.UtilityFeePerBusiness = 0m;
        world.Government.PropertyTaxPerBusiness = 0m;
        world.Government.BusinessCreationCost = 100m;

        world.Residents.Add(new Resident { Id = 1, Money = 500m });
        return world;
    }

    private static Business AddOwnedBusiness(World world, int id, int ownerId, string resourceId)
    {
        var biz = new Business
        {
            Id = id, OwnerId = ownerId, ProducesResourceId = resourceId,
            SellingPrice = world.GetResource(resourceId)!.BasePrice
        };
        world.Businesses.Add(biz);
        world.GetResident(ownerId)!.OwnedBusinessIds.Add(id);
        return biz;
    }

    [Fact]
    public void OwnsFood_CanOpenWood_ButNotSecondFood()
    {
        var world = CreateWorld();
        AddOwnedBusiness(world, id: 1, ownerId: 1, resourceId: "food");

        new BusinessDecisionSystem().Run(world);

        var resident = world.GetResident(1)!;
        Assert.Equal(2, resident.OwnedBusinessIds.Count);          // food + wood
        Assert.Equal(1, world.Businesses.Count(b => b.ProducesResourceId == "food"));
        Assert.Equal(1, world.Businesses.Count(b => b.ProducesResourceId == "wood")); // новый
    }

    [Fact]
    public void OwnsAllTypes_NoNewBusinesses()
    {
        var world = CreateWorld();
        AddOwnedBusiness(world, id: 1, ownerId: 1, resourceId: "food");
        AddOwnedBusiness(world, id: 2, ownerId: 1, resourceId: "wood");

        new BusinessDecisionSystem().Run(world);

        var resident = world.GetResident(1)!;
        Assert.Equal(2, resident.OwnedBusinessIds.Count);          // ничего не добавилось
        Assert.Equal(2, world.Businesses.Count);
    }

    [Fact]
    public void TwoResidents_EachCanOwnOnePerType()
    {
        var world = CreateWorld();
        world.Residents.Add(new Resident { Id = 2, Money = 500m });
        AddOwnedBusiness(world, id: 1, ownerId: 1, resourceId: "food");

        new BusinessDecisionSystem().Run(world);

        // Житель 1 (уже food) открыл wood. У жителя 2 wood уже закрыт дефицитом
        // бизнесом жителя 1, поэтому он открыл food — у каждого по одному на тип.
        Assert.Equal(2, world.GetResident(1)!.OwnedBusinessIds.Count);
        Assert.Single(world.GetResident(2)!.OwnedBusinessIds);
        Assert.Equal(3, world.Businesses.Count); // food(владелец 1) + wood(владелец 1) + food(владелец 2)
    }
}