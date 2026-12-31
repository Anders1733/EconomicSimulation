namespace EconomicSimulation.Nucleus.Constants;

/// <summary>Пороги и веса в решении жителя открыть бизнес.</summary>
public static class BusinessDecisionConstants
{
    /// <summary>Сколько тиков подряд прибыли нужно, чтобы бизнес расширил штат.</summary>
    public const int ExpansionProfitTicks = 3;

    // Требуемая премия над текущим доходом: base + weight * Ambition.
    public const double RequiredPremiumBase = 0.5;
    public const double RequiredPremiumWeight = 0.5;

    // Дисконт за риск: base - weight * Risk.
    public const double RiskDiscountBase = 1.0;
    public const double RiskDiscountWeight = 0.3;

    /// <summary>Антимонополия: житель открывает не чаще одного бизнеса за N тиков.</summary>
    public const int BusinessOpenCooldownTicks = 10;
}