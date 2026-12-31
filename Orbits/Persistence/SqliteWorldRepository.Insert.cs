using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using EconomicSimulation.Nucleus.Money;
using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text.Json;

namespace EconomicSimulation.Orbits.Persistence;

public sealed partial class SqliteWorldRepository
{
    // ---------- Insert helpers ----------

    private static void InsertResource(SqliteConnection c, SqliteTransaction tx, ResourceDefinition r)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"INSERT INTO Resources
    (Id, Name, Type, BasePrice, RegenerationRate, AvailableSupply,
     IsBasicConsumptionGood, OutputPerWorker, RecipeInputsJson, ConsumptionPeriodTicks)
    VALUES ($id, $name, $type, $bp, $reg, $supply, $basic, $opw, $recipe, $period)";
        cmd.Parameters.AddWithValue("$id", r.Id);
        cmd.Parameters.AddWithValue("$name", r.Name);
        cmd.Parameters.AddWithValue("$type", (int)r.Type);
        cmd.Parameters.AddWithValue("$bp", (double)r.BasePrice);
        cmd.Parameters.AddWithValue("$reg", r.RegenerationRate);
        cmd.Parameters.AddWithValue("$supply", r.AvailableSupply);
        cmd.Parameters.AddWithValue("$basic", r.IsBasicConsumptionGood ? 1 : 0);
        cmd.Parameters.AddWithValue("$opw", r.OutputPerWorker);
        cmd.Parameters.AddWithValue("$recipe", JsonSerializer.Serialize(r.Inputs));
        cmd.Parameters.AddWithValue("$period", r.ConsumptionPeriodTicks);
        cmd.ExecuteNonQuery();
    }

    private static void InsertResident(SqliteConnection c, SqliteTransaction tx, Resident r)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"INSERT INTO Residents
    (Id, FirstName, LastName, Attentiveness, Education, Money,
     IsLookingForJob, CurrentJobId, PersonalityJson, ChildrenCount, AverageIncome, LastPoachedTick,
     HiredTick, LastOpenedBusinessTick, IncomeSinceLastTax)
    VALUES ($id, $fn, $ln, $att, $edu, $money, $lf, $cj, $pers, $cc, $ai, $lpt, $ht, $lot, $ist)";
        cmd.Parameters.AddWithValue("$id", r.Id);
        cmd.Parameters.AddWithValue("$fn", r.FirstName);
        cmd.Parameters.AddWithValue("$ln", r.LastName);
        cmd.Parameters.AddWithValue("$att", r.Attentiveness);
        cmd.Parameters.AddWithValue("$edu", r.Education);
        cmd.Parameters.AddWithValue("$money", (double)r.Money);
        cmd.Parameters.AddWithValue("$lf", r.IsLookingForJob ? 1 : 0);
        cmd.Parameters.AddWithValue("$cj", (object?)r.CurrentJobId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$pers", JsonSerializer.Serialize(r.Personality.Traits));
        cmd.Parameters.AddWithValue("$cc", r.ChildrenCount);
        cmd.Parameters.AddWithValue("$ai", (double)r.AverageIncome);
        cmd.Parameters.AddWithValue("$lpt", (object?)r.LastPoachedTick ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$ht", (object?)r.HiredTick ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$lot", (object?)r.LastOpenedBusinessTick ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$ist", (double)r.IncomeSinceLastTax);
        cmd.ExecuteNonQuery();
    }

    private static void InsertBusiness(SqliteConnection c, SqliteTransaction tx, Business b)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"INSERT INTO Businesses
    (Id, Name, OwnerId, ProducesResourceId, BaseOutputPerWorker, OperatingCost,
     SellingPrice, CartelId, InventoryJson, Cash, DistressLevel, WageShortfall,
     TargetWorkerCount, Quality, ProfitStreak, CreatedTick)
    VALUES ($id, $name, $owner, $res, $bopw, $opex, $price, $cartel, $inv,
            $cash, $distress, $shortfall, $target, $quality, $streak, $created)";
        cmd.Parameters.AddWithValue("$id", b.Id);
        cmd.Parameters.AddWithValue("$name", b.Name);
        cmd.Parameters.AddWithValue("$owner", b.OwnerId);
        cmd.Parameters.AddWithValue("$res", b.ProducesResourceId);
        cmd.Parameters.AddWithValue("$bopw", b.BaseOutputPerWorker);
        cmd.Parameters.AddWithValue("$opex", (double)b.OperatingCost);
        cmd.Parameters.AddWithValue("$price", (double)b.SellingPrice);
        cmd.Parameters.AddWithValue("$cartel", (object?)b.CartelId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$inv", JsonSerializer.Serialize(b.Inventory));
        cmd.Parameters.AddWithValue("$cash", (double)b.Cash);
        cmd.Parameters.AddWithValue("$distress", b.DistressLevel);
        cmd.Parameters.AddWithValue("$shortfall", b.WageShortfall ? 1 : 0);
        cmd.Parameters.AddWithValue("$target", b.TargetWorkerCount);
        cmd.Parameters.AddWithValue("$quality", b.Quality);
        cmd.Parameters.AddWithValue("$streak", b.ProfitStreak);
        cmd.Parameters.AddWithValue("$created", b.CreatedTick);
        cmd.ExecuteNonQuery();
    }

    private static void InsertJob(SqliteConnection c, SqliteTransaction tx, Job j)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"INSERT INTO Jobs (Id, BusinessId, WorkerId, Salary, IsOwnerJob, VacantTicks)
                    VALUES ($id, $bid, $wid, $sal, $owner, $vt)";
        cmd.Parameters.AddWithValue("$id", j.Id);
        cmd.Parameters.AddWithValue("$bid", j.BusinessId);
        cmd.Parameters.AddWithValue("$wid", (object?)j.WorkerId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$sal", (double)j.Salary);
        cmd.Parameters.AddWithValue("$owner", j.IsOwnerJob ? 1 : 0);
        cmd.Parameters.AddWithValue("$vt", j.VacantTicks);
        cmd.ExecuteNonQuery();
    }

    private static void InsertCartel(SqliteConnection c, SqliteTransaction tx, Cartel ca)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"INSERT INTO Cartels (Id, Name, PriceMultiplier) VALUES ($id, $name, $pm)";
        cmd.Parameters.AddWithValue("$id", ca.Id);
        cmd.Parameters.AddWithValue("$name", ca.Name);
        cmd.Parameters.AddWithValue("$pm", (double)ca.PriceMultiplier);
        cmd.ExecuteNonQuery();
    }

    private static void InsertCartelMember(SqliteConnection c, SqliteTransaction tx, int cartelId, int bizId)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO CartelMembers (CartelId, BusinessId) VALUES ($cid, $bid)";
        cmd.Parameters.AddWithValue("$cid", cartelId);
        cmd.Parameters.AddWithValue("$bid", bizId);
        cmd.ExecuteNonQuery();
    }

    private static void InsertGovernment(SqliteConnection c, SqliteTransaction tx, Government g)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"INSERT INTO Government
    (Id, Treasury, UtilityFeePerBusiness, UtilityFeePerResident, TaxRatesJson,
     PropertyTaxPerBusiness, PerCapitaTaxPerResident,
     ResidentSubsidyPerTick, BusinessSubsidyPerTick, MinimumWage,
     PriceFloorJson, PriceCeilingJson, UnemploymentBenefit, OperatingCostMultiplier,
     TechnologicalGrowthRate, BusinessCreationCost, ChildCostIncomeMultiplier,
     GovContractIntervalTicks, GovContractBudgetPerSector,
     MaxChildrenPerResident, MaxResidents,
     IncomeTaxFreeMinimum, IncomeTaxBracket10UpTo, IncomeTaxBracket15UpTo)
    VALUES (1, $t, $fb, $fr, $tax, $ptb, $pcr, $rs, $bs, $mw, $pf, $pc, $ub, $ocm, $tgr, $bcc, $ccm, $gci, $gcb, $mcp, $mr, $itfm, $it10, $it15)";
        cmd.Parameters.AddWithValue("$t", (double)g.Treasury);
        cmd.Parameters.AddWithValue("$fb", (double)g.UtilityFeePerBusiness);
        cmd.Parameters.AddWithValue("$fr", (double)g.UtilityFeePerResident);
        cmd.Parameters.AddWithValue("$tax", JsonSerializer.Serialize(g.TaxRates));
        cmd.Parameters.AddWithValue("$ptb", (double)g.PropertyTaxPerBusiness);
        cmd.Parameters.AddWithValue("$pcr", (double)g.PerCapitaTaxPerResident);
        cmd.Parameters.AddWithValue("$rs", (double)g.ResidentSubsidyPerTick);
        cmd.Parameters.AddWithValue("$bs", (double)g.BusinessSubsidyPerTick);
        cmd.Parameters.AddWithValue("$mw", (double)g.MinimumWage);
        cmd.Parameters.AddWithValue("$pf", JsonSerializer.Serialize(g.ResourcePriceFloor));
        cmd.Parameters.AddWithValue("$pc", JsonSerializer.Serialize(g.ResourcePriceCeiling));
        cmd.Parameters.AddWithValue("$ub", (double)g.UnemploymentBenefit);
        cmd.Parameters.AddWithValue("$ocm", (double)g.OperatingCostMultiplier);
        cmd.Parameters.AddWithValue("$tgr", g.TechnologicalGrowthRate);
        cmd.Parameters.AddWithValue("$bcc", (double)g.BusinessCreationCost);
        cmd.Parameters.AddWithValue("$ccm", g.ChildCostIncomeMultiplier);
        cmd.Parameters.AddWithValue("$gci", g.GovContractIntervalTicks);
        cmd.Parameters.AddWithValue("$gcb", (double)g.GovContractBudgetPerSector);
        cmd.Parameters.AddWithValue("$mcp", g.MaxChildrenPerResident);
        cmd.Parameters.AddWithValue("$mr", g.MaxResidents);
        cmd.Parameters.AddWithValue("$itfm", (double)g.IncomeTaxFreeMinimum);
        cmd.Parameters.AddWithValue("$it10", (double)g.IncomeTaxBracket10UpTo);
        cmd.Parameters.AddWithValue("$it15", (double)g.IncomeTaxBracket15UpTo);

        cmd.ExecuteNonQuery();
    }

    private static void UpsertMeta(SqliteConnection c, SqliteTransaction tx, string key, string value)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"INSERT INTO Meta (Key, Value) VALUES ($k, $v)
                            ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value";
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$v", value);
        cmd.ExecuteNonQuery();
    }

}
