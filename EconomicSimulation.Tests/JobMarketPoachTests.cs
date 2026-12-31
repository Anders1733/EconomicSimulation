using EconomicSimulation.Nucleus.Engine.Systems;
using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>
/// Юнит-тесты механики переманивания работников (JobMarketSystem.PoachWorkers):
/// потолок зарплаты по стоимости работника, ограничение шага ставки и кулдаун.
/// </summary>
public sealed class JobMarketPoachTests
{
    // Дефолты жителя: WorkEfficiency = 0.75, DefectRate ≈ 0.165 → выходной множитель ≈ 0.626.
    // Бизнес еды (OutputPerWorker 10, цена 10) → стоимость работника ≈ 62.6.

    private static World CreateWorld()
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food", Name = "Food", Type = ResourceType.Renewable,
            BasePrice = 10m, OutputPerWorker = 10.0,
            IsBasicConsumptionGood = true, ConsumptionPeriodTicks = 1
        });
        return world;
    }

    private static Business AddBusiness(World world, int id, int ownerId, string resourceId, int target, decimal cash)
    {
        var biz = new Business
        {
            Id = id,
            OwnerId = ownerId,
            ProducesResourceId = resourceId,
            SellingPrice = world.GetResource(resourceId)!.BasePrice,
            Cash = cash,
            TargetWorkerCount = target
        };
        world.Businesses.Add(biz);
        return biz;
    }

    private static Job AddFilledJob(World world, Business biz, Resident worker, decimal salary)
    {
        var job = new Job
        {
            Id = world.NextJobId++,
            BusinessId = biz.Id,
            WorkerId = worker.Id,
            Salary = salary,
            IsOwnerJob = false
        };
        biz.Jobs.Add(job);
        worker.CurrentJobId = job.Id;
        worker.IsLookingForJob = false;
        return job;
    }

    private static Job AddVacancy(World world, Business biz, decimal salary)
    {
        var job = new Job
        {
            Id = world.NextJobId++,
            BusinessId = biz.Id,
            Salary = salary,
            IsOwnerJob = false
        };
        biz.Jobs.Add(job);
        return job;
    }

    [Fact]
    public void Poach_MovesWorkerToBetterOffer()
    {
        var world = CreateWorld();
        var ownerA = new Resident { Id = 1, Money = 100m };
        var worker = new Resident { Id = 2, Money = 50m };
        var ownerB = new Resident { Id = 3, Money = 100m };
        world.Residents.Add(ownerA);
        world.Residents.Add(worker);
        world.Residents.Add(ownerB);

        var bizA = AddBusiness(world, 1, 1, "food", target: 1, cash: 100m);
        var jobA = AddFilledJob(world, bizA, worker, salary: 10m);

        var bizB = AddBusiness(world, 2, 3, "food", target: 1, cash: 100m);
        var vacancyB = AddVacancy(world, bizB, salary: 10m);

        world.Tick = 5;
        new JobMarketSystem().Run(world);

        // Предложение = min(62.6×0.95 ≈ 59.5, 10×1.3 = 13) = 13 — выше порога 1.1×.
        Assert.Equal(vacancyB.Id, worker.CurrentJobId);
        Assert.Equal(13m, world.GetJob(vacancyB.Id)!.Salary);
        Assert.True(jobA.IsVacant);                    // старая работа опустела
        Assert.Equal(5, worker.LastPoachedTick);       // метка кулдауна установлена
        Assert.False(worker.IsLookingForJob);
    }

    [Fact]
    public void Poach_OfferCappedByWorkerValue()
    {
        var world = CreateWorld();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "wood", Name = "Wood", Type = ResourceType.Renewable,
            BasePrice = 10m, OutputPerWorker = 2.0
        });

        var ownerA = new Resident { Id = 1 };
        var worker = new Resident { Id = 2 };
        var ownerB = new Resident { Id = 3 };
        world.Residents.Add(ownerA);
        world.Residents.Add(worker);
        world.Residents.Add(ownerB);

        var bizA = AddBusiness(world, 1, 1, "food", target: 1, cash: 100m);
        var jobA = AddFilledJob(world, bizA, worker, salary: 10m);

        var bizB = AddBusiness(world, 2, 3, "wood", target: 1, cash: 100m);
        AddVacancy(world, bizB, salary: 10m);

        world.Tick = 5;
        new JobMarketSystem().Run(world);

        // Стоимость в B = 2×0.75×0.835×10 = 12.525 → потолок 11.90 < 13 (потолок шага 1.3×).
        var newJob = world.GetJob(worker.CurrentJobId!.Value)!;
        Assert.Equal(2, newJob.BusinessId);
        Assert.True(newJob.Salary < 13m);                                                  // сработал потолок по стоимости
        Assert.True(newJob.Salary >= 10m * JobMarketConstants.JobSwitchSalaryThreshold);  // сделка всё же состоялась
    }

    [Fact]
    public void Poach_NoDealWhenWorkerUnprofitable()
    {
        var world = CreateWorld();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "wood", Name = "Wood", Type = ResourceType.Renewable,
            BasePrice = 10m, OutputPerWorker = 0.5
        });

        var ownerA = new Resident { Id = 1 };
        var worker = new Resident { Id = 2 };
        var ownerB = new Resident { Id = 3 };
        world.Residents.Add(ownerA);
        world.Residents.Add(worker);
        world.Residents.Add(ownerB);

        var bizA = AddBusiness(world, 1, 1, "food", target: 1, cash: 100m);
        var jobA = AddFilledJob(world, bizA, worker, salary: 10m);

        var bizB = AddBusiness(world, 2, 3, "wood", target: 1, cash: 100m);
        var vacancyB = AddVacancy(world, bizB, salary: 10m);

        world.Tick = 5;
        new JobMarketSystem().Run(world);

        // Стоимость 3.14 → потолок 2.98 < порога 11 → сделки нет, работник остаётся.
        Assert.Equal(jobA.Id, worker.CurrentJobId);
        Assert.Equal(10m, world.GetJob(jobA.Id)!.Salary);
        Assert.Null(worker.LastPoachedTick);
        Assert.True(vacancyB.IsVacant);
    }

    [Fact]
    public void Poach_CooldownBlocksRepeatAndAllowsLater()
    {
        var world = CreateWorld();
        var ownerA = new Resident { Id = 1 };
        var worker = new Resident { Id = 2 };
        var ownerB = new Resident { Id = 3 };
        var ownerC = new Resident { Id = 4 };
        world.Residents.Add(ownerA);
        world.Residents.Add(worker);
        world.Residents.Add(ownerB);
        world.Residents.Add(ownerC);

        var bizA = AddBusiness(world, 1, 1, "food", target: 1, cash: 100m);
        var jobA = AddFilledJob(world, bizA, worker, salary: 10m);

        var bizB = AddBusiness(world, 2, 3, "food", target: 1, cash: 100m);
        var vacancyB = AddVacancy(world, bizB, salary: 10m);

        var bizC = AddBusiness(world, 3, 4, "food", target: 1, cash: 100m);   // работ пока нет

        world.Tick = 5;
        new JobMarketSystem().Run(world);

        // B переманил за 13; C заблокирован кулдауном (в том же тике).
        Assert.Equal(vacancyB.Id, worker.CurrentJobId);
        Assert.Equal(13m, world.GetJob(vacancyB.Id)!.Salary);
        Assert.All(bizC.Jobs, j => Assert.True(j.IsVacant));

        // Тик 8 — кулдаун не истёк (8−5 = 3 < 10): никто не переманивает.
        world.Tick = 8;
        new JobMarketSystem().Run(world);
        Assert.Equal(vacancyB.Id, worker.CurrentJobId);
        Assert.Equal(13m, world.GetJob(vacancyB.Id)!.Salary);

        // Тик 15 — кулдаун истёк (15−5 = 10): A переманивает обратно за 13×1.3 = 16.9.
        world.Tick = 15;
        new JobMarketSystem().Run(world);
        Assert.Equal(jobA.Id, worker.CurrentJobId);
        Assert.Equal(16.9m, world.GetJob(jobA.Id)!.Salary);
        Assert.Equal(15, worker.LastPoachedTick);
    }

    [Fact]
    public void Poach_DistressedBusinessDoesNotPoach()
    {
        var world = CreateWorld();
        var ownerA = new Resident { Id = 1 };
        var worker = new Resident { Id = 2 };
        var ownerB = new Resident { Id = 3 };
        world.Residents.Add(ownerA);
        world.Residents.Add(worker);
        world.Residents.Add(ownerB);

        var bizA = AddBusiness(world, 1, 1, "food", target: 1, cash: 100m);
        var jobA = AddFilledJob(world, bizA, worker, salary: 10m);

        var bizB = AddBusiness(world, 2, 3, "food", target: 1, cash: 100m);
        bizB.DistressLevel = 1;   // бизнес в кризисе — переманивание запрещено
        var vacancyB = AddVacancy(world, bizB, salary: 10m);

        world.Tick = 5;
        new JobMarketSystem().Run(world);

        Assert.Equal(jobA.Id, worker.CurrentJobId);
        Assert.Null(worker.LastPoachedTick);
    }

    [Fact]
    public void Poach_NoRoomWhenBusinessAtCapacity()
    {
        var world = CreateWorld();
        var ownerA = new Resident { Id = 1 };
        var worker = new Resident { Id = 2 };
        var ownerX = new Resident { Id = 3 };
        var workerX = new Resident { Id = 4 };
        world.Residents.Add(ownerA);
        world.Residents.Add(worker);
        world.Residents.Add(ownerX);
        world.Residents.Add(workerX);

        var bizA = AddBusiness(world, 1, 1, "food", target: 1, cash: 100m);
        var jobA = AddFilledJob(world, bizA, worker, salary: 10m);

        var bizX = AddBusiness(world, 2, 3, "food", target: 1, cash: 100m);  // уже заполнен наёмной работой
        AddFilledJob(world, bizX, workerX, salary: 10m);

        world.Tick = 5;
        new JobMarketSystem().Run(world);

        // У обоих бизнесов filled = target = 1 и вакансий нет → переманивать некуда.
        Assert.Equal(jobA.Id, worker.CurrentJobId);
        Assert.Equal(10m, world.GetJob(jobA.Id)!.Salary);
        Assert.Equal(2, world.Businesses.Sum(b => b.Jobs.Count));   // новых работ не появилось
    }
}