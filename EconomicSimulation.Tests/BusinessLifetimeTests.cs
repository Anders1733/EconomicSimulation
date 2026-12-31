using EconomicSimulation.Nucleus.Engine;
using EconomicSimulation.Nucleus.Observation;
using EconomicSimulation.Nucleus.Engine.Systems;
using EconomicSimulation.Nucleus.State;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>
/// Время жизни бизнеса: CreatedTick ставится при создании и попадает в точку истории.
/// </summary>
public sealed class BusinessLifetimeTests
{
    private static World CreateWorld()
    {
        var world = new World();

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

        // Сборы в ноль — открытие бизнеса детерминированно выгодно.
        world.Government.UtilityFeePerBusiness = 0m;
        world.Government.PropertyTaxPerBusiness = 0m;
        world.Government.BusinessCreationCost = 100m;

        world.Residents.Add(new Resident { Id = 1, Money = 500m });
        return world;
    }

    [Fact]
    public void NewlyOpenedBusiness_CreatedTickEqualsWorldTick()
    {
        var world = CreateWorld();
        world.Tick = 5;

        new BusinessDecisionSystem().Run(world);

        Assert.NotEmpty(world.Businesses);
        Assert.All(world.Businesses, b => Assert.Equal(5, b.CreatedTick));
    }

    [Fact]
    public void BuildHistoryPoint_CapturesBusinessCash()
    {
        var world = CreateWorld();
        var biz = new Business { Id = 1, OwnerId = 1, ProducesResourceId = "food", Cash = 80m };
        world.Businesses.Add(biz);

        var point = AnalyticsCalculator.BuildHistoryPoint(world);

        Assert.Equal(world.Tick, point.Tick);
        Assert.Equal(80m, point.BusinessCash[1]);
    }
}

/// <summary>
/// Персистентность CreatedTick: roundtrip save/load и миграция legacy-строк (-1 → тик загрузки).
/// </summary>
public sealed class BusinessCreatedTickPersistenceTests : RepositoryTestBase
{
    [Fact]
    public void SaveLoad_PreservesCreatedTick()
    {
        var world = CreateSampleWorld();
        world.Businesses[0].CreatedTick = 42;
        Repo.Save(world);

        var loaded = Repo.Load()!;
        Assert.Equal(42, loaded.Businesses[0].CreatedTick);
    }

    [Fact]
    public void LegacyRow_CreatedTickSeededToCurrentTick()
    {
        var world = CreateSampleWorld();   // Tick = 42
        Repo.Save(world);

        // Эмулируем legacy-сохранение: колонка = -1 (бизнес существовал до фичи).
        using (var conn = Repo.OpenConnection())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE Businesses SET CreatedTick = -1";
            cmd.ExecuteNonQuery();
        }

        var loaded = Repo.Load()!;
        Assert.Equal(42, loaded.Businesses[0].CreatedTick);
    }
}