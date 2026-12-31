namespace EconomicSimulation.Nucleus.Constants;

public static class EconomyConstants
{
    /// <summary>Сколько базового блага потребляет один житель за тик.</summary>
    public const double ConsumptionPerResident = 1.0;

    /// <summary>
    /// Скорость рыночной корректировки цены за тик (MarketPriceSystem):
    /// при избыточном спросе цена растёт на эту долю, при избытке — падает.
    /// </summary>
    public const double PriceAdjustmentRate = 0.15;

    /// <summary>Минимальная цена как доля от базовой цены ресурса (коридор рынка).</summary>
    public const double PriceBandMinFactor = 0.5;

    /// <summary>Максимальная цена как доля от базовой цены ресурса (коридор рынка).</summary>
    public const double PriceBandMaxFactor = 2.0;

    /// <summary>
    /// Скорость восстановления запаса возобновляемого ресурса по умолчанию
    /// (единиц за тик). Используется миграцией старых сохранений, где у
    /// возобновляемых ресурсов RegenerationRate не был задан.
    /// </summary>
    public const double DefaultRenewableRegenerationRate = 10.0;
}