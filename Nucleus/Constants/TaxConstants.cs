namespace EconomicSimulation.Nucleus.Constants;

/// <summary>
/// Подоходный налог: период уплаты («месяц») и ставки прогрессивной шкалы.
/// Пороги дохода (границы ступеней) — рычаги государства (Government.IncomeTax*),
/// TaxSystem передаёт их в IncomeTaxFor.
/// Налог платится раз в IncomeTaxSettlementPeriodTicks тиков по заработанному
/// доходу (зарплата + дивиденды), накопленному за период (Resident.IncomeSinceLastTax).
/// </summary>
public static class TaxConstants
{
    /// <summary>Период уплаты подоходного налога в тиках («месяц»).</summary>
    public const int IncomeTaxSettlementPeriodTicks = 30;

    /// <summary>Ставка для части дохода сверх необлагаемого минимума (до порога IncomeTaxBracket10UpTo).</summary>
    public const decimal IncomeTaxRate10 = 0.10m;
    /// <summary>Ставка для части дохода между IncomeTaxBracket10UpTo и IncomeTaxBracket15UpTo.</summary>
    public const decimal IncomeTaxRate15 = 0.15m;
    /// <summary>Ставка для дохода выше IncomeTaxBracket15UpTo.</summary>
    public const decimal IncomeTaxRate25 = 0.25m;

    /// <summary>
    /// Прогрессивный (маргинальный) подоходный налог по месячному заработанному доходу:
    /// границы ступеней (freeMinimum, upTo10, upTo15) задаёт государство.
    /// Монотонность порогов ensured клампом — вырожденная конфигурация
    /// (минимум выше границ) не даёт отрицательного налога.
    /// Калибровка (дефолты): работник с зарплатой 10/тик (300/мес) платит 10;
    /// переманинная зарплата 45/тик (1350/мес) — 172.5.
    /// </summary>
    public static decimal IncomeTaxFor(decimal monthlyIncome, decimal freeMinimum, decimal upTo10, decimal upTo15)
    {
        if (monthlyIncome <= 0m) return 0m;

        var f = Math.Max(0m, freeMinimum);
        var t10 = Math.Max(f, upTo10);
        var t15 = Math.Max(t10, upTo15);
        if (monthlyIncome <= f) return 0m;

        var tax = (Math.Min(monthlyIncome, t10) - f) * IncomeTaxRate10;
        if (monthlyIncome > t10)
        {
            tax += (Math.Min(monthlyIncome, t15) - t10) * IncomeTaxRate15;
            if (monthlyIncome > t15)
                tax += (monthlyIncome - t15) * IncomeTaxRate25;
        }
        return tax;
    }

    /// <summary>Подоходный налог по месячному доходу при дефолтных порогах государства.</summary>
    public static decimal IncomeTaxFor(decimal monthlyIncome) =>
        IncomeTaxFor(monthlyIncome,
            GovernmentDefaults.IncomeTaxFreeMinimum,
            GovernmentDefaults.IncomeTaxBracket10UpTo,
            GovernmentDefaults.IncomeTaxBracket15UpTo);
}