using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using EconomicSimulation.Nucleus.Money;
using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text.Json;

namespace EconomicSimulation.Orbits.Persistence;

public sealed partial class SqliteWorldRepository
{
    private static void ReconstructResidentOwnership(World world)
    {
        foreach (var resident in world.Residents)
            resident.OwnedBusinessIds.Clear();

        foreach (var biz in world.Businesses)
        {
            var owner = world.GetResident(biz.OwnerId);
            if (owner is not null)
                owner.OwnedBusinessIds.Add(biz.Id);
        }
    }

    // ---------- Load helpers ----------

    private static void LoadResources(SqliteConnection c, World w)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT Id, Name, Type, BasePrice, RegenerationRate,
                           AvailableSupply, IsBasicConsumptionGood,
                           OutputPerWorker, RecipeInputsJson, ConsumptionPeriodTicks
                    FROM Resources";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var inputs = JsonSerializer.Deserialize<List<RecipeInput>>(r.GetString(8))
                         ?? new List<RecipeInput>();
            // Миграция старых сохранений: у возобновляемых ресурсов RegenerationRate был 0 —
            // сеем дефолт, чтобы механика восстановления запаса работала и на существующих мирах.
            var rate = r.GetDouble(4);
            var type = (ResourceType)r.GetInt32(2);
            if (type == ResourceType.Renewable && rate <= 0)
                rate = EconomyConstants.DefaultRenewableRegenerationRate;

            var res = new ResourceDefinition
            {
                Id = r.GetString(0),
                Name = r.GetString(1),
                Type = type,
                BasePrice = (decimal)r.GetDouble(3),
                RegenerationRate = rate,
                AvailableSupply = r.GetDouble(5),
                IsBasicConsumptionGood = r.GetInt32(6) != 0,
                OutputPerWorker = r.GetDouble(7),
                Inputs = inputs,
                ConsumptionPeriodTicks = r.GetInt32(9)
            };

            w.Resources.Add(res);
        }
    }

    private static void LoadResidents(SqliteConnection c, World w)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT Id, FirstName, LastName, Attentiveness, Education,
                           Money, IsLookingForJob, CurrentJobId, PersonalityJson,
                           ChildrenCount, AverageIncome, LastPoachedTick,
                           HiredTick, LastOpenedBusinessTick, IncomeSinceLastTax
                    FROM Residents";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var persDict = JsonSerializer.Deserialize<Dictionary<string, double>>(r.GetString(8))
                           ?? new Dictionary<string, double>();
            w.Residents.Add(new Resident
            {
                Id = r.GetInt32(0),
                FirstName = r.GetString(1),
                LastName = r.GetString(2),
                Attentiveness = r.GetDouble(3),
                Education = r.GetDouble(4),
                Money = (decimal)r.GetDouble(5),
                IsLookingForJob = r.GetInt32(6) != 0,
                CurrentJobId = r.IsDBNull(7) ? null : r.GetInt32(7),
                Personality = new Personality(persDict),
                ChildrenCount = r.GetInt32(9),
                AverageIncome = (decimal)r.GetDouble(10),
                LastPoachedTick = r.IsDBNull(11) ? null : r.GetInt32(11),
                HiredTick = r.IsDBNull(12) ? null : r.GetInt32(12),
                LastOpenedBusinessTick = r.IsDBNull(13) ? null : r.GetInt32(13),
                IncomeSinceLastTax = (decimal)r.GetDouble(14)
            });
        }
    }

    private static void LoadBusinesses(SqliteConnection c, World w)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT Id, Name, OwnerId, ProducesResourceId, BaseOutputPerWorker,
                           OperatingCost, SellingPrice, CartelId, InventoryJson,
                           Cash, DistressLevel, WageShortfall, TargetWorkerCount,
                           Quality, ProfitStreak, CreatedTick
                    FROM Businesses";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var inv = JsonSerializer.Deserialize<Dictionary<string, double>>(r.GetString(8))
                      ?? new Dictionary<string, double>();

            var biz = new Business
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                OwnerId = r.GetInt32(2),
                ProducesResourceId = r.GetString(3),
                BaseOutputPerWorker = r.GetDouble(4),
                OperatingCost = (decimal)r.GetDouble(5),
                SellingPrice = (decimal)r.GetDouble(6),
                CartelId = r.IsDBNull(7) ? null : r.GetInt32(7),
                Cash = (decimal)r.GetDouble(9),
                DistressLevel = r.GetInt32(10),
                WageShortfall = r.GetInt32(11) != 0,
                TargetWorkerCount = r.GetInt32(12),
                Quality = r.GetDouble(13),
                ProfitStreak = r.GetInt32(14),
                // Legacy-сохранение (CreatedTick = -1): бизнес «родился» в тике загрузки.
                CreatedTick = r.GetInt32(15) < 0 ? w.Tick : r.GetInt32(15)
            };

            foreach (var kv in inv)
                if (kv.Key != "__revenue__")   // legacy-ключ из старых сохранений — не грузим
                    biz.Inventory[kv.Key] = kv.Value;

            w.Businesses.Add(biz);
        }
    }

    private static void LoadJobs(SqliteConnection c, World w)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id, BusinessId, WorkerId, Salary, IsOwnerJob, VacantTicks FROM Jobs";
        using var r = cmd.ExecuteReader();
        var jobs = new List<Job>();
        while (r.Read())
        {
            jobs.Add(new Job
            {
                Id = r.GetInt32(0),
                BusinessId = r.GetInt32(1),
                WorkerId = r.IsDBNull(2) ? null : r.GetInt32(2),
                Salary = (decimal)r.GetDouble(3),
                IsOwnerJob = r.GetInt32(4) != 0,
                VacantTicks = r.GetInt32(5)
            });
        }

        foreach (var job in jobs)
        {
            var biz = w.GetBusiness(job.BusinessId);
            biz?.Jobs.Add(job);
        }
    }

    private static void LoadCartels(SqliteConnection c, World w)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, PriceMultiplier FROM Cartels";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var cartel = new Cartel
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                PriceMultiplier = (decimal)r.GetDouble(2)
            };

            using var mcmd = c.CreateCommand();
            mcmd.CommandText = "SELECT BusinessId FROM CartelMembers WHERE CartelId = $cid";
            mcmd.Parameters.AddWithValue("$cid", cartel.Id);
            using var mr = mcmd.ExecuteReader();
            while (mr.Read())
                cartel.MemberBusinessIds.Add(mr.GetInt32(0));

            w.Cartels.Add(cartel);
        }
    }

    private static void LoadGovernment(SqliteConnection c, World w)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT Treasury, UtilityFeePerBusiness, UtilityFeePerResident, TaxRatesJson,
                           PropertyTaxPerBusiness, PerCapitaTaxPerResident,
                           ResidentSubsidyPerTick, BusinessSubsidyPerTick, MinimumWage,
                           PriceFloorJson, PriceCeilingJson, UnemploymentBenefit,
                           OperatingCostMultiplier, TechnologicalGrowthRate,
                           BusinessCreationCost, ChildCostIncomeMultiplier,
                           GovContractIntervalTicks, GovContractBudgetPerSector,
                           MaxChildrenPerResident, MaxResidents,
                           IncomeTaxFreeMinimum, IncomeTaxBracket10UpTo, IncomeTaxBracket15UpTo
                    FROM Government WHERE Id = 1";
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return;

        w.Government.Treasury = (decimal)r.GetDouble(0);
        w.Government.UtilityFeePerBusiness = (decimal)r.GetDouble(1);
        w.Government.UtilityFeePerResident = (decimal)r.GetDouble(2);

        var rates = JsonSerializer.Deserialize<Dictionary<string, double>>(r.GetString(3));
        if (rates is not null)
        {
            w.Government.TaxRates.Clear();
            foreach (var kv in rates)
                if (kv.Key != "IncomeTax")   // legacy: подоходный налог теперь ежемесячный прогрессивный (TaxConstants)
                    w.Government.TaxRates[kv.Key] = kv.Value;
        }
        w.Government.PropertyTaxPerBusiness = (decimal)r.GetDouble(4);
        w.Government.PerCapitaTaxPerResident = (decimal)r.GetDouble(5);
        w.Government.ResidentSubsidyPerTick = (decimal)r.GetDouble(6);
        w.Government.BusinessSubsidyPerTick = (decimal)r.GetDouble(7);
        w.Government.MinimumWage = (decimal)r.GetDouble(8);
        var floors = JsonSerializer.Deserialize<Dictionary<string, decimal>>(r.GetString(9));
        if (floors is not null)
        {
            w.Government.ResourcePriceFloor.Clear();
            foreach (var kv in floors) w.Government.ResourcePriceFloor[kv.Key] = kv.Value;
        }
        var ceilings = JsonSerializer.Deserialize<Dictionary<string, decimal>>(r.GetString(10));
        if (ceilings is not null)
        {
            w.Government.ResourcePriceCeiling.Clear();
            foreach (var kv in ceilings) w.Government.ResourcePriceCeiling[kv.Key] = kv.Value;
        }
        w.Government.UnemploymentBenefit = (decimal)r.GetDouble(11);
        w.Government.OperatingCostMultiplier = (decimal)r.GetDouble(12);
        w.Government.TechnologicalGrowthRate = r.GetDouble(13);
        w.Government.BusinessCreationCost = (decimal)r.GetDouble(14);
        w.Government.ChildCostIncomeMultiplier = r.GetDouble(15);
        w.Government.GovContractIntervalTicks = r.GetInt32(16);
        w.Government.GovContractBudgetPerSector = (decimal)r.GetDouble(17);
        w.Government.MaxChildrenPerResident = r.GetInt32(18);
        w.Government.MaxResidents = r.GetInt32(19);
        w.Government.IncomeTaxFreeMinimum = (decimal)r.GetDouble(20);
        w.Government.IncomeTaxBracket10UpTo = (decimal)r.GetDouble(21);
        w.Government.IncomeTaxBracket15UpTo = (decimal)r.GetDouble(22);



    }

    // ---------- Referential integrity ----------

    /// <summary>
    /// Чинит висячие ссылки, которые могли остаться в БД после удалений/ручных правок:
    ///  • житель ссылается на несуществующую работу → ищет работу;
    ///  • работа ссылается на несуществующего работника → становится вакансией;
    ///  • бизнес ссылается на несуществующий картель → вне картеля;
    ///  • картель содержит несуществующие бизнесы → вычистить.
    /// Осиротевшие бизнесы (нет владельца) не удаляются — все системы к ним null-safe.
    /// </summary>
    private static void EnsureReferentialIntegrity(World w)
    {
        var residentIds = w.Residents.Select(r => r.Id).ToHashSet();
        var businessIds = w.Businesses.Select(b => b.Id).ToHashSet();
        var jobIds = w.Businesses.SelectMany(b => b.Jobs).Select(j => j.Id).ToHashSet();
        var cartelIds = w.Cartels.Select(c => c.Id).ToHashSet();

        foreach (var r in w.Residents)
        {
            if (r.CurrentJobId is int jid && !jobIds.Contains(jid))
            {
                r.CurrentJobId = null;
                r.IsLookingForJob = true;
            }
        }

        foreach (var b in w.Businesses)
        {
            if (b.CartelId is int cid && !cartelIds.Contains(cid))
                b.CartelId = null;

            foreach (var j in b.Jobs)
            {
                if (j.WorkerId is int wid && !residentIds.Contains(wid))
                    j.WorkerId = null;   // работа becomes vacant
            }
        }

        foreach (var cartel in w.Cartels)
            cartel.MemberBusinessIds.RemoveAll(bizId => !businessIds.Contains(bizId));
    }
}
