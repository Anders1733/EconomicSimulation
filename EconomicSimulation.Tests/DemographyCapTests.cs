using EconomicSimulation.Application.Simulation.Systems;
using EconomicSimulation.Domain;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>
/// Демографическая стабилизация: рождают только работающие родители
/// (безработные копят субсидии и не должны бесконечно плодить население);
/// рычаги государства — MaxChildrenPerResident и MaxResidents.
/// </summary>
public sealed class DemographyCapTests
{
    private static World CreateWorld()
    {
        var world = new World();
        world.Government.Treasury = 500m;
        world.NextResidentId = 100;
        // ChildCostIncomeMultiplier по умолчанию 10 → порог рождения = 10 × AverageIncome.
        return world;
    }

    /// <summary>Трудоустроенный житель с доходом 10 и деньгами 100 (порог рождения = 100).</summary>
    private static Resident EmployedResident(int id) => new Resident
    {
        Id = id,
        FirstName = "Test",
        LastName = "Employed",
        Money = 100m,
        CurrentJobId = id,
        IncomeThisTick = 10m,
        AverageIncome = 10m,
        IsLookingForJob = false
    };

    [Fact]
    public void UnemployedResident_DoesNotReproduce()
    {
        var world = CreateWorld();
        world.Residents.Add(new Resident
        {
            Id = 1, FirstName = "Idl", LastName = "Rich",
            Money = 100m, IncomeThisTick = 10m, AverageIncome = 10m,
            CurrentJobId = null,          // безработный: деньги есть, но не рождает
            IsLookingForJob = true
        });

        new ReproductionSystem().Run(world);

        Assert.Single(world.Residents);
        Assert.Equal(0, world.Residents[0].ChildrenCount);
        Assert.Equal(100m, world.Residents[0].Money);       // ничего не потрачено на ребёнка
        Assert.Equal(500m, world.Government.Treasury);
    }

    [Fact]
    public void EmployedResident_Reproduces()
    {
        var world = CreateWorld();
        var parent = EmployedResident(1);
        world.Residents.Add(parent);

        new ReproductionSystem().Run(world);

        Assert.Equal(2, world.Residents.Count);
        Assert.Equal(1, parent.ChildrenCount);
        Assert.Equal(0m, parent.Money);                     // 10 × 10 потрачено на ребёнка
        Assert.Equal(600m, world.Government.Treasury);
        Assert.Contains(world.Residents, r => r.Id >= 100); // ребёнок born
    }

    [Fact]
    public void MaxChildrenPerResident_LeverRespected()
    {
        var world = CreateWorld();
        world.Government.MaxChildrenPerResident = 1;
        var parent = EmployedResident(1);
        world.Residents.Add(parent);

        new ReproductionSystem().Run(world);   // рождение #1
        parent.Money = 100m;                   // «заработал» снова
        parent.IncomeThisTick = 10m;
        new ReproductionSystem().Run(world);   // рычаг: только 1 ребёнок

        Assert.Equal(2, world.Residents.Count);
        Assert.Equal(1, parent.ChildrenCount);
    }

    [Fact]
    public void MaxResidents_CapStopsBirths()
    {
        var world = CreateWorld();
        world.Government.MaxResidents = 5;     // без границы: 3 рождения → население 6
        for (var i = 1; i <= 3; i++)
            world.Residents.Add(EmployedResident(i));

        new ReproductionSystem().Run(world);

        Assert.Equal(5, world.Residents.Count);          // остановка на рычаге (в середине цикла)
        Assert.Equal(700m, world.Government.Treasury);   // ровно 2 рождения × 100
    }

    [Fact]
    public void MaxResidents_ZeroMeansUnlimited()
    {
        var world = CreateWorld();
        world.Government.MaxResidents = 0;
        var parent = EmployedResident(1);
        world.Residents.Add(parent);

        new ReproductionSystem().Run(world);

        Assert.Equal(2, world.Residents.Count);          // выключено: рождения идут
    }
}

/// <summary>
/// Персистентность демографических рычагов между Save/Load.
/// </summary>
public sealed class DemographyPersistenceTests : RepositoryTestBase
{
    [Fact]
    public void DemographyLevers_Roundtrip()
    {
        var world = CreateSampleWorld();
        world.Government.MaxChildrenPerResident = 5;
        world.Government.MaxResidents = 77;
        Repo.Save(world);

        var loaded = Repo.Load()!;
        Assert.Equal(5, loaded.Government.MaxChildrenPerResident);
        Assert.Equal(77, loaded.Government.MaxResidents);
    }
}