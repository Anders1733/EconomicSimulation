using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Money;
using EconomicSimulation.Orbits.Persistence;

namespace EconomicSimulation.Tests;

/// <summary>
/// База интеграционных тестов репозитория: временная БД на каждый тест
/// (уникальный путь → тесты не мешают друг другу при параллельном запуске).
/// </summary>
public abstract class RepositoryTestBase : IDisposable
{
    private readonly string _dbPath;
    protected readonly SqliteWorldRepository Repo;

    protected RepositoryTestBase()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"es_repo_{Guid.NewGuid():N}.db");
        Repo = new SqliteWorldRepository(_dbPath);
    }

    public void Dispose()
    {
        try { File.Delete(_dbPath); } catch { }
        try { File.Delete(_dbPath + "-wal"); } catch { }
        try { File.Delete(_dbPath + "-shm"); } catch { }
        GC.SuppressFinalize(this);
    }

    protected static World CreateSampleWorld()
    {
        var world = new World
        {
            Tick = 42,
            NextResidentId = 10,
            NextBusinessId = 10,
            NextJobId = 10,
            NextCartelId = 10,
            TechLevel = 1.05,
            ExternalSector = 7.5m
        };
        world.Rng.State = 123456789UL;

        world.Resources.Add(new ResourceDefinition
        {
            Id = "food",
            Name = "Food",
            Type = ResourceType.Renewable,
            BasePrice = 8m,
            AvailableSupply = 100,
            IsBasicConsumptionGood = true,
            ConsumptionPeriodTicks = 1,
            OutputPerWorker = 5,
            Inputs = Array.Empty<RecipeInput>()
        });
        world.Resources.Add(new ResourceDefinition
        {
            Id = "boards",
            Name = "Boards",
            Type = ResourceType.Renewable,
            BasePrice = 12m,
            AvailableSupply = 0,
            OutputPerWorker = 8,
            Inputs = new[] { new RecipeInput("wood", 2.0) }
        });

        var owner = new Resident
        {
            Id = 1,
            FirstName = "Ann",
            LastName = "Smith",
            Money = 250m,
            Attentiveness = 0.7,
            Education = 0.4,
            IsLookingForJob = false,
            CurrentJobId = 1,
            ChildrenCount = 2,
            AverageIncome = 33.5m,
            IncomeSinceLastTax = 77.5m,
            Personality = Personality.FromTraits(
                (Personality.TraitAmbition, 0.3),
                (Personality.TraitRisk, -0.2))
        };
        var worker = new Resident
        {
            Id = 2,
            FirstName = "Bob",
            LastName = "Jones",
            Money = 30m,
            IsLookingForJob = true,
            LastPoachedTick = 7
        };
        world.Residents.Add(owner);
        world.Residents.Add(worker);

        var biz = new Business
        {
            Id = 1,
            Name = "Smith Food Co.",
            OwnerId = 1,
            Cash = 80m,
            ProducesResourceId = "food",
            SellingPrice = 9m,
            OperatingCost = 20m,
            BaseOutputPerWorker = 5,
            Quality = 25.5,
            DistressLevel = 1,
            WageShortfall = true,
            TargetWorkerCount = 3,
            ProfitStreak = 4
        };
        biz.Inventory["food"] = 12.5;
        biz.Jobs.Add(new Job { Id = 1, BusinessId = 1, WorkerId = 1, Salary = 0m, IsOwnerJob = true });
        biz.Jobs.Add(new Job { Id = 2, BusinessId = 1, WorkerId = 2, Salary = 10m, IsOwnerJob = false, VacantTicks = 3 });
        world.Businesses.Add(biz);

        var cartel = new Cartel { Id = 1, Name = "Food Cartel", PriceMultiplier = 1.5m };
        cartel.MemberBusinessIds.Add(1);
        world.Cartels.Add(cartel);
        biz.CartelId = 1;

        world.Government.Treasury = 500m;
        world.Government.UtilityFeePerResident = 2m;
        world.Government.MinimumWage = 5m;
        world.Government.TaxRates["BusinessIncomeTax"] = 0.25;
        world.Government.IncomeTaxFreeMinimum = 150m;
        world.Government.IncomeTaxBracket10UpTo = 400m;
        world.Government.IncomeTaxBracket15UpTo = 900m;
        world.Government.ResourcePriceFloor["food"] = 3m;
        world.Government.ResourcePriceCeiling["food"] = 20m;

        return world;
    }
}