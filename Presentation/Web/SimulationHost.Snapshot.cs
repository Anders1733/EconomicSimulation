using EconomicSimulation.Application.Setup;
using EconomicSimulation.Application.Simulation;
using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Money;
using EconomicSimulation.Infrastructure.Names;
using EconomicSimulation.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace EconomicSimulation.Presentation.Web;

public sealed partial class SimulationHost
{
    // ---------- Внутреннее ----------

    private World BuildDefaultWorld()
    {
        var world = _builder.Build(o =>
        {
            o.InitialResidents = _settings.InitialResidents;
            o.InitialBusinesses = _settings.InitialBusinesses;
            o.InitialResidentMoney = _settings.InitialResidentMoney;
            o.InitialTreasury = _settings.InitialTreasury;
            o.DefaultPersonality = SimulationDefaults.CreateDefaultPersonality();
        });
        _repo.Save(world);
        return world;
    }

    private static void InsertNames(SqliteConnection conn, SqliteTransaction tx,
                                    string category, params string[] values)
    {
        foreach (var v in values)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO NameLookup (Category, Value) VALUES ($c, $v)";
            cmd.Parameters.AddWithValue("$c", category);
            cmd.Parameters.AddWithValue("$v", v);
            cmd.ExecuteNonQuery();
        }
    }

    private static WorldSnapshot BuildSnapshot(World world)
    {
        var residentNames = world.Residents.ToDictionary(r => r.Id, r => r.FullName);
        var resourceNames = world.Resources.ToDictionary(r => r.Id, r => r.Name);

        var market = world.Businesses
            .Select(b => new MarketListingDto
            {
                ResourceId = b.ProducesResourceId,
                ResourceName = resourceNames.GetValueOrDefault(b.ProducesResourceId, b.ProducesResourceId),
                BusinessId = b.Id,
                BusinessName = b.Name,
                OwnerName = residentNames.GetValueOrDefault(b.OwnerId, "?"),
                Price = b.SellingPrice,
                Quality = b.Quality,
                Stock = b.Inventory.GetValueOrDefault(b.ProducesResourceId)
            })
            .ToList();

        var residents = world.Residents.Select(r =>
        {
            string? jobBusinessName = null;
            var jobIsOwner = false;

            if (r.CurrentJobId is int jid)
            {
                var job = world.GetJob(jid);
                if (job is not null)
                {
                    jobIsOwner = job.IsOwnerJob;
                    jobBusinessName = world.GetBusiness(job.BusinessId)?.Name
                                      ?? $"Бизнес #{job.BusinessId}";
                }
            }

            return new ResidentDto
            {
                Id = r.Id,
                FullName = r.FullName,
                Money = r.Money,
                Attentiveness = r.Attentiveness,
                Education = r.Education,
                DefectRate = r.DefectRate,
                WorkEfficiency = r.WorkEfficiency,
                CurrentJobId = r.CurrentJobId,
                CurrentJobBusinessName = jobBusinessName,
                CurrentJobIsOwner = jobIsOwner,
                IsLookingForJob = r.IsLookingForJob,
                OwnedBusinessIds = r.OwnedBusinessIds.ToList(),
                ChildrenCount = r.ChildrenCount,
                AverageIncome = r.AverageIncome,
                Personality = new Dictionary<string, double>(r.Personality.Traits)
            };
        }).ToList();

        var businesses = world.Businesses.Select(b => new BusinessDto
        {
            Id = b.Id,
            Name = b.Name,
            OwnerId = b.OwnerId,
            OwnerName = residentNames.GetValueOrDefault(b.OwnerId, "?"),
            ProducesResourceId = b.ProducesResourceId,
            ProducesResourceName = resourceNames.GetValueOrDefault(b.ProducesResourceId, b.ProducesResourceId),
            SellingPrice = b.SellingPrice,
            Stock = b.Inventory.Sum(kv => kv.Value),
            Inventory = new Dictionary<string, double>(b.Inventory),
            CartelId = b.CartelId,
            Cash = b.Cash,
            DistressLevel = b.DistressLevel,
            TargetWorkerCount = b.TargetWorkerCount,
            Quality = b.Quality,
            AgeTicks = Math.Max(0, world.Tick - b.CreatedTick),
            Jobs = b.Jobs.Select(j => new JobDto
            {
                Id = j.Id,
                WorkerId = j.WorkerId,
                WorkerName = j.WorkerId is int wid ? residentNames.GetValueOrDefault(wid, "?") : null,
                Salary = j.Salary,
                IsOwnerJob = j.IsOwnerJob,
                IsVacant = j.IsVacant
            }).ToList()
        }).ToList();

        var resources = world.Resources.Select(r =>
        {
            var producers = world.Businesses.Where(b => b.ProducesResourceId == r.Id).ToList();
            var marketStock = producers.Sum(b => b.Inventory.GetValueOrDefault(r.Id));

            return new ResourceDto
            {
                Id = r.Id,
                Name = r.Name,
                Type = r.Type.ToString(),
                BasePrice = r.BasePrice,
                MarketPrice = producers.Count > 0 ? producers.Average(b => b.SellingPrice) : null,
                MinPrice = producers.Count > 0 ? producers.Min(b => b.SellingPrice) : null,
                MaxPrice = producers.Count > 0 ? producers.Max(b => b.SellingPrice) : null,
                MarketQuality = producers.Count > 0 ? producers.Average(b => b.Quality) : null,
                MinQuality = producers.Count > 0 ? producers.Min(b => b.Quality) : null,
                MaxQuality = producers.Count > 0 ? producers.Max(b => b.Quality) : null,
                ProducersCount = producers.Count,
                AvailableSupply = marketStock,
                WorldStock = r.AvailableSupply,
                IsBasicConsumptionGood = r.IsBasicConsumptionGood
            };
        }).ToList();

        var cartels = world.Cartels.Select(c => new CartelDto
        {
            Id = c.Id,
            Name = c.Name,
            PriceMultiplier = c.PriceMultiplier,
            MemberBusinessIds = c.MemberBusinessIds.ToList(),
            MemberNames = c.MemberBusinessIds
                .Select(id => world.Businesses.FirstOrDefault(b => b.Id == id)?.Name ?? $"#{id}")
                .ToList()
        }).ToList();

        return new WorldSnapshot
        {
            Debug = new DebugFlagsDto
            {
                DisableBusinessDecisions = world.Debug.DisableBusinessDecisions,
                DisableBankruptcy = world.Debug.DisableBankruptcy,
                DisableJobMarket = world.Debug.DisableJobMarket,
                DisableProduction = world.Debug.DisableProduction,
                DisableConsumption = world.Debug.DisableConsumption
            },
            Tick = world.Tick,
            Residents = residents,
            Businesses = businesses,
            Resources = resources,
            Cartels = cartels,
            Market = market,
            GovernmentBudget = BuildGovernmentBudget(world),
            Government = new GovernmentDto
            {
                Treasury = world.Government.Treasury,
                TaxRates = new Dictionary<string, double>(world.Government.TaxRates),
                UtilityFeePerBusiness = world.Government.UtilityFeePerBusiness,
                UtilityFeePerResident = world.Government.UtilityFeePerResident,
                PropertyTaxPerBusiness = world.Government.PropertyTaxPerBusiness,
                PerCapitaTaxPerResident = world.Government.PerCapitaTaxPerResident,
                ResidentSubsidyPerTick = world.Government.ResidentSubsidyPerTick,
                BusinessSubsidyPerTick = world.Government.BusinessSubsidyPerTick,
                UnemploymentBenefit = world.Government.UnemploymentBenefit,
                MinimumWage = world.Government.MinimumWage,
                OperatingCostMultiplier = world.Government.OperatingCostMultiplier,
                PriceFloor = new Dictionary<string, decimal>(world.Government.ResourcePriceFloor),
                TechnologicalGrowthRate = world.Government.TechnologicalGrowthRate,
                BusinessCreationCost = world.Government.BusinessCreationCost,
                ChildCostIncomeMultiplier = world.Government.ChildCostIncomeMultiplier,
                GovContractIntervalTicks = world.Government.GovContractIntervalTicks,
                GovContractBudgetPerSector = world.Government.GovContractBudgetPerSector,
                MaxChildrenPerResident = world.Government.MaxChildrenPerResident,
                MaxResidents = world.Government.MaxResidents,
                IncomeTaxFreeMinimum = world.Government.IncomeTaxFreeMinimum,
                IncomeTaxBracket10UpTo = world.Government.IncomeTaxBracket10UpTo,
                IncomeTaxBracket15UpTo = world.Government.IncomeTaxBracket15UpTo,
                PriceCeiling = new Dictionary<string, decimal>(world.Government.ResourcePriceCeiling)
            },
            Aggregate = new AggregateDto
            {
                ResidentCount = world.Residents.Count,
                BusinessCount = world.Businesses.Count,
                CartelCount = world.Cartels.Count,
                AvgResidentMoney = world.Residents.Count > 0 ? world.Residents.Average(r => r.Money) : 0m,
                TotalResidentMoney = world.Residents.Sum(r => r.Money),
                TotalStock = businesses.Sum(b => b.Stock),
                UnemployedCount = world.Residents.Count(r => r.CurrentJobId is null),
                MoneySupply = world.TotalMoneySupply,
                ExternalSector = world.ExternalSector,
                DistressedBusinessCount = world.Businesses.Count(b => b.DistressLevel > 0),
                VacanciesCount = world.Businesses.SelectMany(b => b.Jobs).Count(j => j.IsVacant && !j.IsOwnerJob)
            },
            Analytics = BuildAnalytics(world)
        };
    }

    private static GovernmentBudgetDto BuildGovernmentBudget(World world)
    {
        var result = new GovernmentBudgetDto { Tick = world.Tick };
        var entries = world.Ledger.Entries;
        var windows = new[] { 1, 10, 30 };

        foreach (var w in windows)
        {
            var fromTick = world.Tick - w + 1;
            decimal incomeTotal = 0m, expenseTotal = 0m;
            var inc = new Dictionary<string, decimal>();
            var exp = new Dictionary<string, decimal>();

            // Ledger append-only и упорядочен по Tick — идём с конца, пока не вышли за окно.
            for (var i = entries.Count - 1; i >= 0; i--)
            {
                var e = entries[i];
                if (e.Tick < fromTick) break;

                if (e.To == AccountIds.Government)
                {
                    incomeTotal += e.Amount;
                    inc[e.Reason] = inc.GetValueOrDefault(e.Reason) + e.Amount;
                }
                if (e.From == AccountIds.Government)
                {
                    expenseTotal += e.Amount;
                    exp[e.Reason] = exp.GetValueOrDefault(e.Reason) + e.Amount;
                }
            }

            result.Windows.Add(new GovernmentBudgetWindowDto
            {
                Ticks = w,
                IncomeTotal = incomeTotal,
                ExpenseTotal = expenseTotal,
                Net = incomeTotal - expenseTotal,
                IncomeByReason = inc,
                ExpenseByReason = exp
            });
        }

        return result;
    }

    private static AnalyticsDto BuildAnalytics(World world) => new AnalyticsDto
    {
        Gini = AnalyticsCalculator.Gini(world),
        UnemploymentRate = AnalyticsCalculator.UnemploymentRate(world),
        MarketHhi = AnalyticsCalculator.MarketHHI(world),
        PriceLevel = AnalyticsCalculator.PriceLevel(world)
    };

}
