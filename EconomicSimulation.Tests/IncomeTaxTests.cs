using EconomicSimulation.Nucleus.Engine.Systems;
using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using EconomicSimulation.Nucleus.Money;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>
/// Прогрессивная шкала подоходного налога (TaxConstants): маргинальные ступени
/// по доходу за «месяц».
/// </summary>
public sealed class IncomeTaxScaleTests
{
    [Fact]
    public void IncomeTaxFor_MarginalBrackets()
    {
        Assert.Equal(0m, TaxConstants.IncomeTaxFor(0m));
        Assert.Equal(0m, TaxConstants.IncomeTaxFor(180m));
        Assert.Equal(0m, TaxConstants.IncomeTaxFor(200m));            // необлагаемый минимум
        Assert.Equal(10m, TaxConstants.IncomeTaxFor(300m));           // (300−200) × 10%
        Assert.Equal(30m, TaxConstants.IncomeTaxFor(500m));           // 2-я ступень добавляет 300×10%
        Assert.Equal(135m, TaxConstants.IncomeTaxFor(1200m));         // 3-я: +700×15%
        Assert.Equal(172.5m, TaxConstants.IncomeTaxFor(1350m));       // 4-я: +150×25%
    }

    [Fact]
    public void IncomeTaxFor_CustomGovernmentThresholds()
    {
        // Необлагаемый минимум 100, 10% до 400, 15% до 1000.
        Assert.Equal(0m, TaxConstants.IncomeTaxFor(100m, 100m, 400m, 1000m));
        Assert.Equal(20m, TaxConstants.IncomeTaxFor(300m, 100m, 400m, 1000m));   // (300−100)×10%
        Assert.Equal(30m, TaxConstants.IncomeTaxFor(400m, 100m, 400m, 1000m));   // 300×10%
        Assert.Equal(60m, TaxConstants.IncomeTaxFor(600m, 100m, 400m, 1000m));   // 30 + 200×15%
        Assert.Equal(170m, TaxConstants.IncomeTaxFor(1200m, 100m, 400m, 1000m)); // 30 + 600×15% + 200×25%
    }

    [Fact]
    public void IncomeTaxFor_DegenerateThresholds_AreClamped()
    {
        // «Минимум» 300, «границы» 200/100 — пороги клампятся к монотонности.
        Assert.Equal(50m, TaxConstants.IncomeTaxFor(500m, 300m, 200m, 100m));    // (500−300)×25%
    }
}

/// <summary>
/// Ежемесячная уплата подоходного налога в TaxSystem: settlement на границе
/// «месяца», необлагаемый минимум, кламп по остатку.
/// </summary>
public sealed class IncomeTaxSettlementTests
{
    private static World CreateSettlementWorld()
    {
        var world = new World { Tick = TaxConstants.IncomeTaxSettlementPeriodTicks };
        // Обнуляем сборы — активна только уплата подоходного налога.
        world.Government.UtilityFeePerResident = 0m;
        return world;
    }

    [Fact]
    public void Settlement_AtMonthBoundary_TaxesAccumulatedIncome()
    {
        var world = CreateSettlementWorld();
        var r = new Resident { Id = 1, Money = 300m, IncomeSinceLastTax = 300m };
        world.Residents.Add(r);

        new TaxSystem().Run(world);

        Assert.Equal(10m, world.Government.Treasury);               // (300−200) × 10%
        Assert.Equal(290m, r.Money);
        Assert.Equal(0m, r.IncomeSinceLastTax);                      // «месяц» закрыт
        Assert.Contains(world.Ledger.Entries, e => e.Reason == MoneyReason.IncomeTax);
    }

    [Fact]
    public void NoSettlement_BeforeMonthBoundary()
    {
        var world = new World { Tick = TaxConstants.IncomeTaxSettlementPeriodTicks - 1 };
        world.Government.UtilityFeePerResident = 0m;
        var r = new Resident { Id = 1, Money = 300m, IncomeSinceLastTax = 300m };
        world.Residents.Add(r);

        new TaxSystem().Run(world);

        Assert.Equal(300m, r.Money);
        Assert.Equal(0m, world.Government.Treasury);
        Assert.Equal(300m, r.IncomeSinceLastTax);                    // месяц ещё не наступил
        Assert.Empty(world.Ledger.Entries);
    }

    [Fact]
    public void FreeMinimum_BelowTaxFreeMinimum_NoTax()
    {
        var world = CreateSettlementWorld();
        var r = new Resident { Id = 1, Money = 180m, IncomeSinceLastTax = 180m };
        world.Residents.Add(r);

        new TaxSystem().Run(world);

        Assert.Equal(180m, r.Money);                                 // необлагаемый минимум — налога нет
        Assert.Equal(0m, r.IncomeSinceLastTax);                      // но «месяц» закрыт
        Assert.Empty(world.Ledger.Entries);
    }

    [Fact]
    public void Settlement_ClampsToResidentBalance()
    {
        var world = CreateSettlementWorld();
        var r = new Resident { Id = 1, Money = 5m, IncomeSinceLastTax = 300m };
        world.Residents.Add(r);

        new TaxSystem().Run(world);

        Assert.Equal(5m, world.Government.Treasury);                 // только то, что было
        Assert.Equal(0m, r.Money);
        Assert.Equal(0m, r.IncomeSinceLastTax);
    }

    [Fact]
    public void Settlement_UsesGovernmentThresholds()
    {
        var world = CreateSettlementWorld();
        world.Government.IncomeTaxFreeMinimum = 0m;    // необлагаемый минимум отключён
        var r = new Resident { Id = 1, Money = 300m, IncomeSinceLastTax = 300m };
        world.Residents.Add(r);

        new TaxSystem().Run(world);

        Assert.Equal(30m, world.Government.Treasury);  // 300 × 10% (без необлагаемого минимума)
        Assert.Equal(0m, r.IncomeSinceLastTax);
    }
}

/// <summary>
/// Зарплата и дивиденды платятся валом и копятся в Resident.IncomeSinceLastTax —
/// подоходный налог собирает TaxSystem ежемесячно, а не удерживает каждый тик.
/// </summary>
public sealed class MonthlyIncomeAccumulationTests
{
    [Fact]
    public void Dividend_OwnerAccumulatesIncome_AfterCorporateTax()
    {
        var world = new World();
        var owner = new Resident { Id = 1, Money = 0m };
        world.Residents.Add(owner);
        var biz = new Business { Id = 1, OwnerId = 1, Cash = 200m };  // дефолты: opex 20, utility 5
        world.Businesses.Add(biz);

        new BusinessAccountingSystem().Run(world);

        // После opex(20)+utility(5): кэш 175. Резерв = (20+5)×2 = 50 → дивиденд 125.
        // Корпоративный налог 20% = 25; владельцу — 100 валом (подоходный — ежемесячный).
        Assert.Equal(100m, owner.Money);
        Assert.Equal(100m, owner.IncomeSinceLastTax);
        Assert.Equal(50m, world.Government.Treasury);   // 20 opex + 5 utility + 25 корпоративный
        Assert.Equal(50m, biz.Cash);                    // рабочий резерв остался
        Assert.DoesNotContain(world.Ledger.Entries, e => e.Reason == MoneyReason.IncomeTax);
    }
}

/// <summary>
/// Legacy-сохранение (TaxRatesJson с IncomeTax): ключ вычищается при загрузке —
/// подоходный налог теперь ежемесячный прогрессивный, а не ставка.
/// </summary>
public sealed class IncomeTaxPersistenceTests : RepositoryTestBase
{
    [Fact]
    public void LegacyIncomeTax_InTaxRatesJson_StrippedOnLoad()
    {
        var world = CreateSampleWorld();
        Repo.Save(world);

        // Ручная порча БД: JSON налогов из сохранения до реформы.
        using var conn = Repo.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE Government SET TaxRatesJson = '{""IncomeTax"":0.13,""BusinessIncomeTax"":0.2,""ConsumptionTax"":0.05}' WHERE Id = 1";
        cmd.ExecuteNonQuery();

        var loaded = Repo.Load()!;
        Assert.False(loaded.Government.TaxRates.ContainsKey("IncomeTax"));
        Assert.Equal(0.2, loaded.Government.TaxRates["BusinessIncomeTax"]);
        Assert.Equal(0.05, loaded.Government.TaxRates["ConsumptionTax"]);
    }
}