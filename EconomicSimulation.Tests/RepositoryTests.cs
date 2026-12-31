using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Money;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>Интеграционные тесты SqliteWorldRepository: roundtrip и целостность ссылок.</summary>
public sealed class RepositoryTests : RepositoryTestBase
{
    [Fact]
    public void SaveLoad_RoundTrip_PreservesWorld()
    {
        var world = CreateSampleWorld();
        Repo.Save(world);
        var loaded = Repo.Load();

        Assert.NotNull(loaded);

        // Метаданные.
        Assert.Equal(world.Tick, loaded!.Tick);
        Assert.Equal(world.Rng.State, loaded.Rng.State);
        Assert.Equal(world.NextResidentId, loaded.NextResidentId);
        Assert.Equal(world.NextBusinessId, loaded.NextBusinessId);
        Assert.Equal(world.NextJobId, loaded.NextJobId);
        Assert.Equal(world.NextCartelId, loaded.NextCartelId);
        Assert.Equal(world.TechLevel, loaded.TechLevel);
        Assert.Equal(world.ExternalSector, loaded.ExternalSector);

        // Сущности.
        Assert.Equal(2, loaded.Resources.Count);
        Assert.Equal(2, loaded.Residents.Count);
        Assert.Single(loaded.Businesses);
        Assert.Single(loaded.Cartels);

        var owner = loaded.GetResident(1)!;
        Assert.Equal("Ann", owner.FirstName);
        Assert.Equal(250m, owner.Money);
        Assert.Equal(0.7, owner.Attentiveness);
        Assert.Equal(0.4, owner.Education);
        Assert.Equal(2, owner.ChildrenCount);
        Assert.Equal(33.5m, owner.AverageIncome);
        Assert.Equal(77.5m, owner.IncomeSinceLastTax);       // накопитель подоходного налога переживает roundtrip
        Assert.Equal(1, owner.CurrentJobId);
        Assert.False(owner.IsLookingForJob);
        Assert.Equal(0.3, owner.Personality[Personality.TraitAmbition]);
        Assert.Equal(-0.2, owner.Personality[Personality.TraitRisk]);
        Assert.Equal(0.0, owner.Personality[Personality.TraitGreed]);   // не заданная черта
        Assert.Contains(1, owner.OwnedBusinessIds);                     // восстанавливается при загрузке
        Assert.Null(owner.LastPoachedTick);                             // никогда не переманивался

        var worker = loaded.GetResident(2)!;
        Assert.Equal(7, worker.LastPoachedTick);                        // поле переманивания переживает roundtrip

        var biz = loaded.GetBusiness(1)!;
        Assert.Equal(80m, biz.Cash);
        Assert.Equal(9m, biz.SellingPrice);
        Assert.Equal(25.5, biz.Quality);
        Assert.Equal(1, biz.DistressLevel);
        Assert.True(biz.WageShortfall);
        Assert.Equal(3, biz.TargetWorkerCount);
        Assert.Equal(4, biz.ProfitStreak);
        Assert.Equal(12.5, biz.Inventory["food"]);
        Assert.Equal(1, biz.CartelId);
        Assert.Equal(2, biz.Jobs.Count);
        Assert.Equal(3, biz.Jobs.First(j => j.Id == 2).VacantTicks);

        var cartel = loaded.Cartels.First();
        Assert.Equal("Food Cartel", cartel.Name);
        Assert.Equal(1.5m, cartel.PriceMultiplier);
        Assert.Equal(new[] { 1 }, cartel.MemberBusinessIds);

        Assert.Equal(500m, loaded.Government.Treasury);
        Assert.Equal(2m, loaded.Government.UtilityFeePerResident);
        Assert.Equal(5m, loaded.Government.MinimumWage);
        Assert.Equal(0.25, loaded.Government.TaxRates["BusinessIncomeTax"]);
        Assert.Equal(150m, loaded.Government.IncomeTaxFreeMinimum);
        Assert.Equal(400m, loaded.Government.IncomeTaxBracket10UpTo);
        Assert.Equal(900m, loaded.Government.IncomeTaxBracket15UpTo);
        Assert.Equal(3m, loaded.Government.ResourcePriceFloor["food"]);
        Assert.Equal(20m, loaded.Government.ResourcePriceCeiling["food"]);

        // Ресурс с рецептом.
        var boards = loaded.GetResource("boards")!;
        Assert.Single(boards.Inputs);
        Assert.Equal("wood", boards.Inputs[0].ResourceId);
        Assert.Equal(2.0, boards.Inputs[0].AmountPerOutput);
    }

    [Fact]
    public void Load_EmptyDatabase_ReturnsNull()
    {
        Assert.Null(Repo.Load());
    }

    [Fact]
    public void Load_RepairsDanglingReferences()
    {
        var world = CreateSampleWorld();
        Repo.Save(world);

        // Ручная порча БД: висячие ссылки.
        using var conn = Repo.OpenConnection();
        void Exec(string sql)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }
        Exec("UPDATE Residents SET CurrentJobId = 999 WHERE Id = 1");
        Exec("UPDATE Jobs SET WorkerId = 888 WHERE Id = 2");
        Exec("UPDATE Businesses SET CartelId = 777 WHERE Id = 1");
        Exec("INSERT INTO CartelMembers (CartelId, BusinessId) VALUES (1, 666)");

        var loaded = Repo.Load();
        Assert.NotNull(loaded);

        var owner = loaded!.GetResident(1)!;
        Assert.Null(owner.CurrentJobId);           // работы 999 нет
        Assert.True(owner.IsLookingForJob);        // снова ищет работу

        var biz = loaded.GetBusiness(1)!;
        Assert.Null(biz.CartelId);                 // картеля 777 нет

        var workerJob = biz.Jobs.First(j => j.Id == 2);
        Assert.Null(workerJob.WorkerId);           // жителя 888 нет
        Assert.True(workerJob.IsVacant);

        var cartel = loaded.Cartels.First();
        Assert.DoesNotContain(666, cartel.MemberBusinessIds);
        Assert.Contains(1, cartel.MemberBusinessIds);
    }

    [Fact]
    public void Load_SeesDefaultRegenerationForOldSaves()
    {
        var world = new World();
        world.Resources.Add(new ResourceDefinition
        {
            Id = "food", Name = "Food", Type = ResourceType.Renewable, BasePrice = 8m
            // RegenerationRate = 0 — как в старых сохранениях
        });
        world.Resources.Add(new ResourceDefinition
        {
            Id = "iron", Name = "Iron", Type = ResourceType.NonRenewable, BasePrice = 15m
        });
        Repo.Save(world);
        var loaded = Repo.Load()!;

        Assert.True(loaded.GetResource("food")!.RegenerationRate > 0);    // возобновляемый получил дефолтную скорость
        Assert.Equal(0.0, loaded.GetResource("iron")!.RegenerationRate);  // невозобновляемый остался нулевым
    }
}