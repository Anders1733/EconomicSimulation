using EconomicSimulation.Nucleus.Constants;

namespace EconomicSimulation.Nucleus.State;

public sealed class Government
{
    public decimal Treasury { get; set; }

    /// <summary>Процентные налоги (ставки 0..1). Подоходный налог из списка убран:
    /// он платится раз в 30 тиков по прогрессивной шкале (TaxConstants).</summary>
    public Dictionary<string, double> TaxRates { get; } = new()
    {
        ["BusinessIncomeTax"] = GovernmentDefaults.BusinessIncomeTaxRate,
        ["ConsumptionTax"] = GovernmentDefaults.ConsumptionTaxRate
    };

    /// <summary>Имена процентных налогов, которые знает модель (whitelist для SetTax).
    /// "IncomeTax" исключён — подоходный теперь ежемесячный прогрессивный.</summary>
    public static readonly string[] KnownTaxNames =
    {
        "BusinessIncomeTax",
        "ConsumptionTax"
    };

    // ---- Абсолютные сборы (за тик) ----

    /// <summary>Коммуналка с каждого бизнеса за тик (абсолютная сумма).</summary>
    public decimal UtilityFeePerBusiness { get; set; } = GovernmentDefaults.UtilityFeePerBusiness;

    /// <summary>Коммуналка с каждого жителя за тик (абсолютная сумма).</summary>
    public decimal UtilityFeePerResident { get; set; } = GovernmentDefaults.UtilityFeePerResident;

    /// <summary>Имущественный налог с бизнеса за тик (абсолютная сумма).</summary>
    public decimal PropertyTaxPerBusiness { get; set; } = GovernmentDefaults.PropertyTaxPerBusiness;

    /// <summary>Подушный налог с жителя за тик (абсолютная сумма).</summary>
    public decimal PerCapitaTaxPerResident { get; set; } = GovernmentDefaults.PerCapitaTaxPerResident;

    // ---- Субсидии (за тик) ----

    public decimal ResidentSubsidyPerTick { get; set; } = GovernmentDefaults.ResidentSubsidyPerTick;
    public decimal BusinessSubsidyPerTick { get; set; } = GovernmentDefaults.BusinessSubsidyPerTick;

    // ---- Регулирование ----

    /// <summary>Минимальная зарплата. Бизнесы не могут платить меньше.</summary>
    public decimal MinimumWage { get; set; } = GovernmentDefaults.MinimumWage;

    /// <summary>Минимальная цена ресурса (resourceId -> цена).</summary>
    public Dictionary<string, decimal> ResourcePriceFloor { get; } = new();

    /// <summary>Максимальная цена ресурса (resourceId -> цена).</summary>
    public Dictionary<string, decimal> ResourcePriceCeiling { get; } = new();

    public decimal GetRate(string name) =>
        TaxRates.TryGetValue(name, out var r) ? (decimal)r : 0m;

    /// <summary>Пособие по безработице (только безработным, за тик).</summary>
    public decimal UnemploymentBenefit { get; set; } = GovernmentDefaults.UnemploymentBenefit;
    public decimal OperatingCostMultiplier { get; set; } = GovernmentDefaults.OperatingCostMultiplier;
    /// <summary>Темп технологического роста качества товаров (доля за тик).</summary>
    public double TechnologicalGrowthRate { get; set; } = GovernmentDefaults.TechnologicalGrowthRate;
    /// <summary>Сколько нужно иметь и сколько списывается при открытии бизнеса.</summary>
    public decimal BusinessCreationCost { get; set; } = GovernmentDefaults.BusinessCreationCost;

    /// <summary>Стоимость ребёнка в средних доходах (10 = 10 средних доходов).</summary>
    public double ChildCostIncomeMultiplier { get; set; } = GovernmentDefaults.ChildCostIncomeMultiplier;

    // ---- Рычаги демографии (стабильность населения) ----
    /// <summary>Максимум детей на одного жителя (0 — рождения выключены).</summary>
    public int MaxChildrenPerResident { get; set; } = GovernmentDefaults.MaxChildrenPerResident;

    /// <summary>Максимум жителей в мире; рождения останавливаются при достижении (0 — без ограничения).</summary>
    public int MaxResidents { get; set; } = GovernmentDefaults.MaxResidents;

    // ---- Подоходный налог: пороги дохода для прогрессивной шкалы ----
    /// <summary>Необлагаемый минимум месячного заработанного дохода (доход ниже — налога нет).</summary>
    public decimal IncomeTaxFreeMinimum { get; set; } = GovernmentDefaults.IncomeTaxFreeMinimum;

    /// <summary>Верхний предел дохода для ставки 10% (заработанный доход за месяц).</summary>
    public decimal IncomeTaxBracket10UpTo { get; set; } = GovernmentDefaults.IncomeTaxBracket10UpTo;

    /// <summary>Верхний предел дохода для ставки 15% (заработанный доход за месяц).</summary>
    public decimal IncomeTaxBracket15UpTo { get; set; } = GovernmentDefaults.IncomeTaxBracket15UpTo;

    // ---- Госзаказ (стабилизация спроса: государство инициирует основную движуху) ----
    /// <summary>Периодичность госзаказа в тиках (0 = выключено).</summary>
    public int GovContractIntervalTicks { get; set; } = GovernmentDefaults.GovContractIntervalTicks;
    /// <summary>Бюджет госзаказа на один сектор ресурсов за один закуп.</summary>
    public decimal GovContractBudgetPerSector { get; set; } = GovernmentDefaults.GovContractBudgetPerSector;
}