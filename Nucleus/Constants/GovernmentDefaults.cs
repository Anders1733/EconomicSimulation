namespace EconomicSimulation.Nucleus.Constants;

/// <summary>Начальные настройки государства (до вмешательства игрока).</summary>
public static class GovernmentDefaults
{
    public const double BusinessIncomeTaxRate = 0.20;
    public const double ConsumptionTaxRate = 0.05;

    /// <summary>Подоходный налог: необлагаемый минимум месячного заработанного дохода.</summary>
    public const decimal IncomeTaxFreeMinimum = 200m;
    /// <summary>Подоходный налог: верхний предел дохода для ставки 10%.</summary>
    public const decimal IncomeTaxBracket10UpTo = 500m;
    /// <summary>Подоходный налог: верхний предел дохода для ставки 15%.</summary>
    public const decimal IncomeTaxBracket15UpTo = 1200m;

    public const decimal UtilityFeePerBusiness = 5m;
    public const decimal UtilityFeePerResident = 1m;
    public const decimal PropertyTaxPerBusiness = 0m;
    public const decimal PerCapitaTaxPerResident = 0m;
    public const decimal ResidentSubsidyPerTick = 2m;   // базовое пособие (было 0)
    public const decimal UnemploymentBenefit = 4m;   // пособие по безработице (было 0)
    public const decimal BusinessSubsidyPerTick = 0m;
    public const decimal MinimumWage = 0m;
    /// <summary>Множитель операционных издержек бизнеса (регуляторная нагрузка). 1 = полный opex.</summary>
    public const decimal OperatingCostMultiplier = 1m;
    /// <summary>Технологический рост: доля прироста качества товаров за тик (0.007 = +0.7%).</summary>
    public const double TechnologicalGrowthRate = 0.007;
    public const decimal BusinessCreationCost = 100m;
    public const double ChildCostIncomeMultiplier = 10.0;

    /// <summary>Максимум детей на одного жителя (рычаг демографии; 0 — рождения выключены).</summary>
    public const int MaxChildrenPerResident = 2;

    /// <summary>Максимум жителей в мире (рычаг демографии; 0 — без ограничения).</summary>
    public const int MaxResidents = 200;

    /// <summary>Госзаказ: периодичность в тиках (0 = выключен).</summary>
    public const int GovContractIntervalTicks = 10;
    /// <summary>Госзаказ: бюджет на один сектор ресурсов за один закуп.</summary>
    public const decimal GovContractBudgetPerSector = 100m;
}