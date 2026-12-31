namespace EconomicSimulation.Nucleus.Constants;

public static class DemographyConstants
{
    /// <summary>Сколько средних доходов нужно накопить для рождения ребёнка.</summary>
    public const decimal CapitalToIncomeRatio = 10m;

    /// <summary>Коэффициент сглаживания среднего дохода (0.1 ≈ окно 10 тиков).</summary>
    public const decimal AverageIncomeAlpha = 0.1m;
}