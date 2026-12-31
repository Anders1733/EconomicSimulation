using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using EconomicSimulation.Nucleus.Money;
using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text.Json;

namespace EconomicSimulation.Orbits.Persistence;

public sealed partial class SqliteWorldRepository
{
    private void EnsureSchema()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();

        cmd.CommandText = @"
            PRAGMA foreign_keys = ON;

            CREATE TABLE IF NOT EXISTS NameLookup (
                Id       INTEGER PRIMARY KEY AUTOINCREMENT,
                Category TEXT NOT NULL,
                Value    TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_NameLookup_Category ON NameLookup(Category);

            CREATE TABLE IF NOT EXISTS Resources (
                Id                    TEXT PRIMARY KEY,
                Name                  TEXT NOT NULL,
                Type                  INTEGER NOT NULL,
                BasePrice             REAL NOT NULL,
                RegenerationRate      REAL NOT NULL,
                AvailableSupply       REAL NOT NULL,
                IsBasicConsumptionGood INTEGER NOT NULL,
                OutputPerWorker       REAL NOT NULL DEFAULT 10,
                RecipeInputsJson      TEXT NOT NULL DEFAULT '[]',
                ConsumptionPeriodTicks INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS Residents (
                Id            INTEGER PRIMARY KEY,
                FirstName     TEXT NOT NULL,
                LastName      TEXT NOT NULL,
                Attentiveness REAL NOT NULL,
                Education     REAL NOT NULL,
                Money         REAL NOT NULL,
                IsLookingForJob INTEGER NOT NULL,
                CurrentJobId  INTEGER,
                PersonalityJson TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Businesses (
                Id                 INTEGER PRIMARY KEY,
                Name               TEXT NOT NULL,
                OwnerId            INTEGER NOT NULL,
                ProducesResourceId TEXT NOT NULL,
                BaseOutputPerWorker REAL NOT NULL,
                OperatingCost      REAL NOT NULL,
                SellingPrice       REAL NOT NULL,
                CartelId           INTEGER,
                InventoryJson      TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Jobs (
                Id         INTEGER PRIMARY KEY,
                BusinessId INTEGER NOT NULL,
                WorkerId   INTEGER,
                Salary     REAL NOT NULL,
                IsOwnerJob INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Cartels (
                Id              INTEGER PRIMARY KEY,
                Name            TEXT NOT NULL,
                PriceMultiplier REAL NOT NULL
            );

            CREATE TABLE IF NOT EXISTS CartelMembers (
                CartelId   INTEGER NOT NULL,
                BusinessId INTEGER NOT NULL,
                PRIMARY KEY (CartelId, BusinessId)
            );

            CREATE TABLE IF NOT EXISTS Government (
                Id                     INTEGER PRIMARY KEY CHECK (Id = 1),
                Treasury               REAL NOT NULL,
                UtilityFeePerBusiness  REAL NOT NULL,
                UtilityFeePerResident  REAL NOT NULL,
                TaxRatesJson           TEXT NOT NULL,
                BusinessCreationCost   REAL NOT NULL DEFAULT 100,
                ChildCostIncomeMultiplier REAL NOT NULL DEFAULT 10
            );

            CREATE TABLE IF NOT EXISTS Meta (
                Key   TEXT PRIMARY KEY,
                Value TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS MoneyLedger (
                Id     INTEGER PRIMARY KEY AUTOINCREMENT,
                Tick   INTEGER NOT NULL,
                [From] TEXT NOT NULL,
                [To]   TEXT NOT NULL,
                Amount REAL NOT NULL,
                Reason TEXT NOT NULL,
                Source TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_MoneyLedger_Tick ON MoneyLedger(Tick);

            CREATE TABLE IF NOT EXISTS AnalyticsHistory (
                Id               INTEGER PRIMARY KEY AUTOINCREMENT,
                Tick             INTEGER NOT NULL,
                MoneySupply      REAL NOT NULL,
                UnemploymentRate REAL NOT NULL,
                Gini             REAL NOT NULL,
                PriceLevel       REAL NOT NULL,
                PricesJson       TEXT NOT NULL DEFAULT '{}',
                BusinessCashJson TEXT NOT NULL DEFAULT '{}'
            );

            CREATE INDEX IF NOT EXISTS IX_AnalyticsHistory_Tick ON AnalyticsHistory(Tick);
        ";
        cmd.ExecuteNonQuery();
        EnsureSchemaColumns(conn);
    }

    /// <summary>
    /// Идемпотентная миграция схемы: добавляет недостающие колонки таблиц.
    /// Единый источник истины — массив specs; наличие колонок проверяется
    /// через PRAGMA (кэш на таблицу).
    /// </summary>
    private static void EnsureSchemaColumns(SqliteConnection conn)
    {
        var specs = new (string Table, string Column, string Ddl)[]
        {
            ("Businesses", "Cash", "REAL NOT NULL DEFAULT 0"),
            ("Businesses", "DistressLevel", "INTEGER NOT NULL DEFAULT 0"),
            ("Businesses", "WageShortfall", "INTEGER NOT NULL DEFAULT 0"),
            ("Businesses", "TargetWorkerCount", "INTEGER NOT NULL DEFAULT 1"),
            ("Businesses", "Quality", "REAL NOT NULL DEFAULT 20"),
            ("Businesses", "ProfitStreak", "INTEGER NOT NULL DEFAULT 0"),
            ("Businesses", "CreatedTick", "INTEGER NOT NULL DEFAULT -1"),  // -1 = legacy-сохранение (колонки не было)
            ("Residents", "LastPoachedTick", "INTEGER"),   // NULL = никогда не переманивался
            ("Residents", "HiredTick", "INTEGER"),              // NULL = не трудоустроен / legacy
            ("Residents", "LastOpenedBusinessTick", "INTEGER"), // NULL = никогда не открывал бизнес
            ("Jobs", "VacantTicks", "INTEGER NOT NULL DEFAULT 0"),
            ("Residents", "ChildrenCount", "INTEGER NOT NULL DEFAULT 0"),
            ("Residents", "AverageIncome", "REAL NOT NULL DEFAULT 0"),
            ("Residents", "IncomeSinceLastTax", "REAL NOT NULL DEFAULT 0"),   // накопитель подоходного налога за «месяц»
            ("Government", "UnemploymentBenefit", "REAL NOT NULL DEFAULT 0"),
            ("Government", "OperatingCostMultiplier", "REAL NOT NULL DEFAULT 1"),
            ("Government", "PropertyTaxPerBusiness", "REAL NOT NULL DEFAULT 0"),
            ("Government", "PerCapitaTaxPerResident", "REAL NOT NULL DEFAULT 0"),
            ("Government", "ResidentSubsidyPerTick", "REAL NOT NULL DEFAULT 0"),
            ("Government", "BusinessSubsidyPerTick", "REAL NOT NULL DEFAULT 0"),
            ("Government", "MinimumWage", "REAL NOT NULL DEFAULT 0"),
            ("Government", "PriceFloorJson", "TEXT NOT NULL DEFAULT '{}'"),
            ("Government", "PriceCeilingJson", "TEXT NOT NULL DEFAULT '{}'"),
            ("Government", "BusinessCreationCost", "REAL NOT NULL DEFAULT 100"),
            ("Government", "ChildCostIncomeMultiplier", "REAL NOT NULL DEFAULT 10"),
            ("Government", "TechnologicalGrowthRate", "REAL NOT NULL DEFAULT 0.007"),
            ("Government", "GovContractIntervalTicks", "INTEGER NOT NULL DEFAULT 10"),
            ("Government", "GovContractBudgetPerSector", "REAL NOT NULL DEFAULT 100"),
            ("Government", "MaxChildrenPerResident", "INTEGER NOT NULL DEFAULT 2"),
            ("Government", "MaxResidents", "INTEGER NOT NULL DEFAULT 200"),
            ("Government", "IncomeTaxFreeMinimum", "REAL NOT NULL DEFAULT 200"),
            ("Government", "IncomeTaxBracket10UpTo", "REAL NOT NULL DEFAULT 500"),
            ("Government", "IncomeTaxBracket15UpTo", "REAL NOT NULL DEFAULT 1200"),
            ("Resources", "OutputPerWorker", "REAL NOT NULL DEFAULT 10"),
            ("Resources", "RecipeInputsJson", "TEXT NOT NULL DEFAULT '[]'"),
            ("Resources", "ConsumptionPeriodTicks", "INTEGER NOT NULL DEFAULT 1")
        };

        var known = new Dictionary<string, HashSet<string>>();
        foreach (var (table, column, ddl) in specs)
        {
            if (!known.TryGetValue(table, out var cols))
            {
                var set = new HashSet<string>();
                using var pragmaCmd = conn.CreateCommand();
                pragmaCmd.CommandText = $"PRAGMA table_info({table})";
                using var pragmaReader = pragmaCmd.ExecuteReader();
                while (pragmaReader.Read()) set.Add(pragmaReader.GetString(1));
                cols = set;
                known[table] = cols;
            }
            if (cols.Contains(column)) continue;

            using var alterCmd = conn.CreateCommand();
            alterCmd.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {ddl}";
            alterCmd.ExecuteNonQuery();
        }
    }

}
