using EconomicSimulation.Nucleus.Engine.Systems;
using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using EconomicSimulation.Nucleus.Money;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>
/// Механики стабилизации: госзаказ (GovContractsSystem), карьерная защита от увольнений,
/// кулдаун открытия бизнесов (антимонополия).
/// </summary>
public sealed class GovContractsTests
{
    private static World CreateWorld()
    {
        var world = new World();
        world.Government.Treasury = 500m;
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food", Name = "Food", Type = ResourceType.Renewable,
            BasePrice = 8m, OutputPerWorker = 5.0,
            IsBasicConsumptionGood = true, ConsumptionPeriodTicks = 1
        });
        var biz = new Business
        {
            Id = 1, OwnerId = 1, ProducesResourceId = "food",
            SellingPrice = 8m, Cash = 0m
        };
        biz.Inventory["food"] = 10;
        world.Businesses.Add(biz);
        return world;
    }

    [Fact]
    public void AtInterval_BuysStockAndPaysBusiness()
    {
        var world = CreateWorld();
        world.Government.GovContractIntervalTicks = 5;
        world.Government.GovContractBudgetPerSector = 100m;
        world.Tick = 5;

        new GovContractsSystem().Run(world);

        var biz = world.Businesses.Single();
        // Бюджет 100 / цена 8 = 12.5 > склад 10 → закупается весь склад за 80.
        Assert.Equal(80m, biz.Cash);
        Assert.Equal(0, biz.Inventory["food"]);
        Assert.Equal(420m, world.Government.Treasury);
        Assert.Contains(world.Ledger.Entries,
            e => e.Reason == MoneyReason.GovProcurement && e.From == AccountIds.Government);
        Assert.Contains(world.ResourceLedger.Entries,
            e => e.Reason == ResourceReason.SaleToGovernment && e.Delta < 0);
    }

    [Fact]
    public void TreasuryTooSmall_PurchaseIsClamped()
    {
        var world = CreateWorld();
        world.Government.Treasury = 10m;
        world.Government.GovContractIntervalTicks = 1;

        new GovContractsSystem().Run(world);

        var biz = world.Businesses.Single();
        Assert.Equal(10m, biz.Cash);               // казна обнулилась
        Assert.Equal(8.75, biz.Inventory["food"]); // куплено 10 / 8 = 1.25
        Assert.Equal(0m, world.Government.Treasury);
    }

    [Fact]
    public void BetweenIntervals_NoPurchase()
    {
        var world = CreateWorld();
        world.Government.GovContractIntervalTicks = 10;
        world.Tick = 5;

        new GovContractsSystem().Run(world);

        Assert.Equal(0m, world.Businesses.Single().Cash);
        Assert.Equal(500m, world.Government.Treasury);
    }

    [Fact]
    public void IntervalZero_Disabled()
    {
        var world = CreateWorld();
        world.Government.GovContractIntervalTicks = 0;
        world.Tick = 10;

        new GovContractsSystem().Run(world);

        Assert.Equal(0m, world.Businesses.Single().Cash);
    }

    [Fact]
    public void BudgetSplitBetweenProducers()
    {
        var world = CreateWorld();
        world.Government.GovContractIntervalTicks = 1;
        world.Government.GovContractBudgetPerSector = 100m;

        var biz2 = new Business
        {
            Id = 2, OwnerId = 1, ProducesResourceId = "food",
            SellingPrice = 8m, Cash = 0m
        };
        biz2.Inventory["food"] = 10;
        world.Businesses.Add(biz2);

        new GovContractsSystem().Run(world);

        // 100 на сектор / 2 производителя = 50 каждому → по 6.25 ед. за 50.
        Assert.Equal(50m, world.Businesses.First(b => b.Id == 1).Cash);
        Assert.Equal(50m, world.Businesses.First(b => b.Id == 2).Cash);
        Assert.Equal(3.75, world.Businesses.First(b => b.Id == 1).Inventory["food"]);
    }
}

/// <summary>
/// Карьерная защита: новичок (HiredTick свежий) не увольняется при кэш-краче,
/// «старожил» — увольняется.
/// </summary>
public sealed class TenureProtectionTests
{
    private static World CreateWorld(int hiredTick)
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food", Name = "Food", Type = ResourceType.Renewable,
            BasePrice = 10m, OutputPerWorker = 10.0,
            IsBasicConsumptionGood = true, ConsumptionPeriodTicks = 1
        });

        var owner = new Resident { Id = 1, Money = 0m };
        var worker = new Resident { Id = 2, Money = 0m };
        world.Residents.Add(owner);
        world.Residents.Add(worker);

        var biz = new Business
        {
            Id = 1, OwnerId = 1, ProducesResourceId = "food",
            SellingPrice = 100m, Cash = 0m, TargetWorkerCount = 1
        };
        var ownerJob = new Job { Id = 1, BusinessId = 1, WorkerId = 1, Salary = 0m, IsOwnerJob = true };
        var workerJob = new Job { Id = 2, BusinessId = 1, WorkerId = 2, Salary = 10m, IsOwnerJob = false };
        biz.Jobs.Add(ownerJob);
        biz.Jobs.Add(workerJob);
        world.Businesses.Add(biz);

        worker.CurrentJobId = workerJob.Id;
        worker.IsLookingForJob = false;
        worker.HiredTick = hiredTick;
        return world;
    }

    [Fact]
    public void RecentlyHired_IsNotFiredOnCashCrunch()
    {
        var world = CreateWorld(0);
        world.Tick = 5;   // 5 − 0 = 5 < TenureProtectionTicks (10) → защита

        new JobMarketSystem().Run(world);

        Assert.Equal(2, world.GetJob(2)!.WorkerId);
        Assert.False(world.GetResident(2)!.IsLookingForJob);
    }

    [Fact]
    public void LongEmployed_IsFiredOnCashCrunch()
    {
        var world = CreateWorld(-100);
        world.Tick = 5;   // 5 − (−100) = 105 ≥ 10 → не защищён

        new JobMarketSystem().Run(world);

        Assert.Null(world.GetJob(2)!.WorkerId);
        Assert.True(world.GetResident(2)!.IsLookingForJob);
    }
}

/// <summary>
/// Антимонополия: кулдаун открытия — житель не открывает второй бизнес сразу,
/// но открывает его после истечения кулдауна.
/// </summary>
public sealed class BusinessOpeningCooldownTests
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
        world.Government.UtilityFeePerBusiness = 0m;
        world.Government.PropertyTaxPerBusiness = 0m;
        world.Government.BusinessCreationCost = 100m;
        world.Residents.Add(new Resident { Id = 1, Money = 500m });
        return world;
    }

    [Fact]
    public void CooldownBlocksSecondOpeningImmediately()
    {
        var world = CreateWorld();
        world.Tick = 0;

        new BusinessDecisionSystem().Run(world);
        var resident = world.GetResident(1)!;
        Assert.Single(resident.OwnedBusinessIds);
        Assert.Equal(0, resident.LastOpenedBusinessTick);

        new BusinessDecisionSystem().Run(world);   // тот же тик — кулдаун не истёк
        Assert.Single(resident.OwnedBusinessIds);
    }

    [Fact]
    public void AfterCooldown_ResidentCanOpenAgain()
    {
        var world = CreateWorld();
        new BusinessDecisionSystem().Run(world);
        var resident = world.GetResident(1)!;
        Assert.Single(resident.OwnedBusinessIds);

        world.Tick = BusinessDecisionConstants.BusinessOpenCooldownTicks;  // кулдаун истёк

        new BusinessDecisionSystem().Run(world);
        Assert.Equal(2, resident.OwnedBusinessIds.Count);
    }
}

/// <summary>
/// Персистентность новых полей: HiredTick / LastOpenedBusinessTick у жителей
/// и параметры госзаказа у государства переживают Save/Load.
/// </summary>
public sealed class StabilityPersistenceTests : RepositoryTestBase
{
    [Fact]
    public void ResidentStabilityFields_Roundtrip()
    {
        var world = CreateSampleWorld();
        world.Residents.First(r => r.Id == 2).HiredTick = 7;
        world.Residents.First(r => r.Id == 1).LastOpenedBusinessTick = 42;
        Repo.Save(world);

        var loaded = Repo.Load()!;
        Assert.Equal(7, loaded.Residents.First(r => r.Id == 2).HiredTick);
        Assert.Equal(42, loaded.Residents.First(r => r.Id == 1).LastOpenedBusinessTick);
        Assert.Null(loaded.Residents.First(r => r.Id == 2).LastOpenedBusinessTick);
    }

    [Fact]
    public void GovContractSettings_Roundtrip()
    {
        var world = CreateSampleWorld();
        world.Government.GovContractIntervalTicks = 25;
        world.Government.GovContractBudgetPerSector = 333m;
        Repo.Save(world);

        var loaded = Repo.Load()!;
        Assert.Equal(25, loaded.Government.GovContractIntervalTicks);
        Assert.Equal(333m, loaded.Government.GovContractBudgetPerSector);
    }
}