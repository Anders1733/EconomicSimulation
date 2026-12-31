using EconomicSimulation.Nucleus.Engine;
using EconomicSimulation.Nucleus.Observation;
using EconomicSimulation.Nucleus.State;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>Юнит-тесты аналитических метрик (AnalyticsCalculator).</summary>
public sealed class AnalyticsCalculatorTests
{
    [Fact]
    public void Gini_EqualWealth_IsZero()
    {
        var world = new World();
        for (var i = 0; i < 5; i++)
            world.Residents.Add(new Resident { Id = i + 1, Money = 100m });

        Assert.Equal(0.0, AnalyticsCalculator.Gini(world), 9);
    }

    [Fact]
    public void Gini_OneRichOnePoor_IsHalf()
    {
        // n=2: у одного всё → Gini = (n−1)/n = 0.5
        var world = new World();
        world.Residents.Add(new Resident { Id = 1, Money = 0m });
        world.Residents.Add(new Resident { Id = 2, Money = 100m });

        Assert.Equal(0.5, AnalyticsCalculator.Gini(world), 9);
    }

    [Fact]
    public void Gini_EmptyWorld_IsZero()
    {
        Assert.Equal(0.0, AnalyticsCalculator.Gini(new World()));
    }

    [Fact]
    public void UnemploymentRate_CountsResidentsWithoutJob()
    {
        var world = new World();
        var employed = new Resident { Id = 1, Money = 50m, CurrentJobId = 1 };
        var unemployed = new Resident { Id = 2, Money = 50m, IsLookingForJob = true };
        world.Residents.Add(employed);
        world.Residents.Add(unemployed);

        // 1 безработный из 2 жителей → 50%
        Assert.Equal(50.0, AnalyticsCalculator.UnemploymentRate(world), 9);
    }

    private static World CreateMarketWorld(params int[] workersPerBusiness)
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food", Name = "Food", Type = ResourceType.Renewable,
            BasePrice = 10m, OutputPerWorker = 5.0
        });
        var bizId = 1;
        foreach (var workers in workersPerBusiness)
        {
            var biz = new Business { Id = bizId++, OwnerId = bizId, ProducesResourceId = "food", SellingPrice = 10m };
            for (var w = 0; w < workers; w++)
            {
                var residentId = world.NextResidentId++;
                world.Residents.Add(new Resident { Id = residentId, Money = 10m });
                biz.Jobs.Add(new Job
                {
                    Id = world.NextJobId++,
                    BusinessId = biz.Id,
                    WorkerId = residentId,
                    Salary = 0m,
                    IsOwnerJob = false
                });
            }
            world.Businesses.Add(biz);
        }
        return world;
    }

    [Fact]
    public void MarketHHI_SingleProducer_IsOne()
    {
        var world = CreateMarketWorld(1);

        Assert.Equal(1.0, AnalyticsCalculator.MarketHHI(world), 9);
    }

    [Fact]
    public void MarketHHI_EqualProducers_IsHalf()
    {
        // 2 производителя с равной мощностью → 0.5² + 0.5² = 0.5
        var world = CreateMarketWorld(1, 1);

        Assert.Equal(0.5, AnalyticsCalculator.MarketHHI(world), 9);
    }

    [Fact]
    public void MarketHHI_NoProducers_IsZero()
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food", Name = "Food", Type = ResourceType.Renewable, BasePrice = 10m
        });

        Assert.Equal(0.0, AnalyticsCalculator.MarketHHI(world), 9);
    }

    [Fact]
    public void PriceLevel_TwiceBase_IsTwo()
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food", Name = "Food", Type = ResourceType.Renewable, BasePrice = 10m
        });
        world.Businesses.Add(new Business { Id = 1, OwnerId = 1, ProducesResourceId = "food", SellingPrice = 20m });

        Assert.Equal(2.0, AnalyticsCalculator.PriceLevel(world), 9);
    }

    [Fact]
    public void PriceLevel_NoProducers_IsOne()
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food", Name = "Food", Type = ResourceType.Renewable, BasePrice = 10m
        });

        Assert.Equal(1.0, AnalyticsCalculator.PriceLevel(world), 9);
    }
}