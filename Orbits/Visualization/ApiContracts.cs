namespace EconomicSimulation.Orbits.Visualization;

// ---- Ответы ----
public sealed record GovernmentBudgetDto
{
    public int Tick { get; init; }
    public List<GovernmentBudgetWindowDto> Windows { get; init; } = new();
}

public sealed record GovernmentBudgetWindowDto
{
    public int Ticks { get; init; }
    public decimal IncomeTotal { get; init; }
    public decimal ExpenseTotal { get; init; }
    public decimal Net { get; init; }
    public Dictionary<string, decimal> IncomeByReason { get; init; } = new();
    public Dictionary<string, decimal> ExpenseByReason { get; init; } = new();
}
public sealed record SimulationSettingsDto
{
    public int InitialResidents { get; init; }
    public int InitialBusinesses { get; init; }
    public decimal InitialResidentMoney { get; init; }
    public decimal InitialTreasury { get; init; }
}
public sealed record MarketListingDto
{
    public string ResourceId { get; init; } = "";
    public string ResourceName { get; init; } = "";
    public int BusinessId { get; init; }
    public string BusinessName { get; init; } = "";
    public string OwnerName { get; init; } = "";
    public decimal Price { get; init; }
    public double Quality { get; init; }
    public double Stock { get; init; }
}
public sealed record DebugFlagsDto
{
    public bool DisableBusinessDecisions { get; init; }
    public bool DisableBankruptcy { get; init; }
    public bool DisableJobMarket { get; init; }
    public bool DisableProduction { get; init; }
    public bool DisableConsumption { get; init; }
}

public sealed record DebugWarningsDto
{
    public int Count { get; init; }
    public List<string> Messages { get; init; } = new();
}

public sealed record ResourceLedgerEntryDto
{
    public int Tick { get; init; }
    public int BusinessId { get; init; }
    public string BusinessName { get; init; } = "";
    public string ResourceId { get; init; } = "";
    public string ResourceName { get; init; } = "";
    public double Delta { get; init; }
    public string Reason { get; init; } = "";
    public string Source { get; init; } = "";
}

public sealed record ResourceLedgerQueryResult
{
    public int Count { get; init; }
    public int TotalMatching { get; init; }
    public List<ResourceLedgerEntryDto> Entries { get; init; } = new();
}

public sealed record ResourceLedgerFiltersDto
{
    public List<string> Reasons { get; init; } = new();
}

public sealed record ResourceLedgerSummaryDto
{
    public int Tick { get; init; }
    public int TotalEntries { get; init; }
    public int CurrentTickEntries { get; init; }
    public Dictionary<string, double> CurrentTickByReason { get; init; } = new();
}

public sealed record UpdateDebugFlagsRequest
{
    public bool? DisableBusinessDecisions { get; init; }
    public bool? DisableBankruptcy { get; init; }
    public bool? DisableJobMarket { get; init; }
    public bool? DisableProduction { get; init; }
    public bool? DisableConsumption { get; init; }
}
public sealed record LedgerEntryDto
{
    public int Tick { get; init; }
    public string From { get; init; } = "";
    public string To { get; init; } = "";
    public decimal Amount { get; init; }
    public string Reason { get; init; } = "";
    public string Source { get; init; } = "";
}

public sealed record LedgerQueryResult
{
    public int Count { get; init; }
    public int TotalMatching { get; init; }
    public List<LedgerEntryDto> Entries { get; init; } = new();
}

public sealed record LedgerFiltersDto
{
    public List<string> Reasons { get; init; } = new();
    public List<string> VirtualSources { get; init; } = new();
    public List<string> VirtualSinks { get; init; } = new();
}

public sealed record LedgerSummaryDto
{
    public int Tick { get; init; }
    public decimal TotalMoneySupply { get; init; }
    public decimal ExternalSector { get; init; }
    public decimal Treasury { get; init; }
    public int LedgerEntriesTotal { get; init; }
    public int LedgerEntriesCurrentTick { get; init; }
    public Dictionary<string, decimal> CurrentTickByReason { get; init; } = new();
}

public sealed record WorldSnapshot
{
    public int Tick { get; init; }
    public List<ResidentDto> Residents { get; init; } = new();
    public List<BusinessDto> Businesses { get; init; } = new();
    public List<ResourceDto> Resources { get; init; } = new();
    public List<CartelDto> Cartels { get; init; } = new();
    public GovernmentDto Government { get; init; } = new();
    public AggregateDto Aggregate { get; init; } = new();
    public DebugFlagsDto Debug { get; init; } = new();
    public List<MarketListingDto> Market { get; init; } = new();
    public GovernmentBudgetDto GovernmentBudget { get; init; } = new();
    public AnalyticsDto Analytics { get; init; } = new();
}

public sealed record ResidentDto
{
    public int Id { get; init; }
    public string FullName { get; init; } = "";
    public decimal Money { get; init; }
    public double Attentiveness { get; init; }
    public double Education { get; init; }
    public double DefectRate { get; init; }
    public double WorkEfficiency { get; init; }
    public int? CurrentJobId { get; init; }
    public string? CurrentJobBusinessName { get; init; }
    public bool CurrentJobIsOwner { get; init; }
    public bool IsLookingForJob { get; init; }
    public List<int> OwnedBusinessIds { get; init; } = new();
    public int ChildrenCount { get; init; }
    public decimal AverageIncome { get; init; }
    public Dictionary<string, double> Personality { get; init; } = new();
}

public sealed record BusinessDto
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public int OwnerId { get; init; }
    public string OwnerName { get; init; } = "";
    public string ProducesResourceId { get; init; } = "";
    public string ProducesResourceName { get; init; } = "";
    public decimal SellingPrice { get; init; }
    public double Stock { get; init; }
    public Dictionary<string, double> Inventory { get; init; } = new();
    public int? CartelId { get; init; }
    public List<JobDto> Jobs { get; init; } = new();

    public decimal Cash { get; init; }
    public int DistressLevel { get; init; }
    public int TargetWorkerCount { get; init; }
    public double Quality { get; init; }

    /// <summary>Возраст бизнеса в тиках (текущий тик − CreatedTick).</summary>
    public int AgeTicks { get; init; }
}

public sealed record JobDto
{
    public int Id { get; init; }
    public int? WorkerId { get; init; }
    public string? WorkerName { get; init; }
    public decimal Salary { get; init; }
    public bool IsOwnerJob { get; init; }
    public bool IsVacant { get; init; }
}

public sealed record ResourceDto
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Type { get; init; } = "";
    public decimal BasePrice { get; init; }

    /// <summary>Средняя текущая цена по производителям. null, если ресурс никто не производит.</summary>
    public decimal? MarketPrice { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }

    /// <summary>Сколько бизнесов производят ресурс.</summary>
    public int ProducersCount { get; init; }

    /// <summary>Рыночный запас: суммарный склад производителей (то, что можно купить прямо сейчас).</summary>
    public double AvailableSupply { get; init; }

    /// <summary>Мировой запас (ResourceDefinition.AvailableSupply): запас добывающихся ресурсов,
    /// который восстанавливается каждый тик и истощается добычей.</summary>
    public double WorldStock { get; init; }
    public bool IsBasicConsumptionGood { get; init; }

    public double? MarketQuality { get; init; }
    public double? MinQuality { get; init; }
    public double? MaxQuality { get; init; }
}

public sealed record CartelDto
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public decimal PriceMultiplier { get; init; }
    public List<int> MemberBusinessIds { get; init; } = new();
    public List<string> MemberNames { get; init; } = new();
}

public sealed record GovernmentDto
{
    public decimal Treasury { get; init; }
    public Dictionary<string, double> TaxRates { get; init; } = new();

    public decimal UtilityFeePerBusiness { get; init; }
    public decimal UtilityFeePerResident { get; init; }
    public decimal PropertyTaxPerBusiness { get; init; }
    public decimal PerCapitaTaxPerResident { get; init; }
    public decimal OperatingCostMultiplier { get; init; }

    public decimal ResidentSubsidyPerTick { get; init; }
    public decimal BusinessSubsidyPerTick { get; init; }
    public decimal UnemploymentBenefit { get; init; }

    public decimal MinimumWage { get; init; }

    public Dictionary<string, decimal> PriceFloor { get; init; } = new();
    public Dictionary<string, decimal> PriceCeiling { get; init; } = new();
    public decimal BusinessCreationCost { get; init; }
    public double ChildCostIncomeMultiplier { get; init; }
    public double TechnologicalGrowthRate { get; init; }

    /// <summary>Госзаказ: период в тиках (0 = выключен).</summary>
    public int GovContractIntervalTicks { get; init; }
    /// <summary>Госзаказ: бюджет на сектор за один закуп.</summary>
    public decimal GovContractBudgetPerSector { get; init; }

    /// <summary>Демография: максимум детей на жителя (0 — рождения выключены).</summary>
    public int MaxChildrenPerResident { get; init; }
    /// <summary>Демография: максимум жителей в мире (0 — без ограничения).</summary>
    public int MaxResidents { get; init; }

    /// <summary>Подоходный налог: необлагаемый минимум месячного дохода.</summary>
    public decimal IncomeTaxFreeMinimum { get; init; }
    /// <summary>Подоходный налог: верхний предел дохода для ставки 10%.</summary>
    public decimal IncomeTaxBracket10UpTo { get; init; }
    /// <summary>Подоходный налог: верхний предел дохода для ставки 15%.</summary>
    public decimal IncomeTaxBracket15UpTo { get; init; }
}

public sealed record AggregateDto
{
    public int ResidentCount { get; init; }
    public int BusinessCount { get; init; }
    public int CartelCount { get; init; }
    public decimal AvgResidentMoney { get; init; }
    public decimal TotalResidentMoney { get; init; }
    public double TotalStock { get; init; }
    public int UnemployedCount { get; init; }
    public int VacanciesCount { get; init; }
    public decimal MoneySupply { get; init; }
    public decimal ExternalSector { get; init; }
    public int DistressedBusinessCount { get; init; }
}

public sealed record AnalyticsDto
{
    /// <summary>Коэффициент Джини богатства жителей (0 — равенство, 1 — максимальное неравенство).</summary>
    public double Gini { get; init; }

    /// <summary>Доля безработных, % от всех жителей.</summary>
    public double UnemploymentRate { get; init; }

    /// <summary>Индекс Херфиндаля–Хиршмана рыночной концентрации (0…1):
    /// среднее по ресурсам сумм квадратов долей мощностей производителей.
    /// 1 — монополия, ниже — конкурентнее.</summary>
    public double MarketHhi { get; init; }

    /// <summary>Уровень цен: среднее отношение рыночной цены к базовой
    /// по производимым ресурсам (1.0 — цены на базовом уровне).</summary>
    public double PriceLevel { get; init; }
}

public sealed record HistoryPointDto
{
    public int Tick { get; init; }
    public decimal MoneySupply { get; init; }
    public double UnemploymentRate { get; init; }
    public double Gini { get; init; }
    public double PriceLevel { get; init; }

    /// <summary>Средние цены продажи по ресурсам (id → цена).</summary>
    public Dictionary<string, double> Prices { get; init; } = new();

    /// <summary>Балансы бизнесов (businessId → cash) — для графиков баланса при раскрытии строки.</summary>
    public Dictionary<int, decimal> BusinessCash { get; init; } = new();
}

public sealed record HistoryResponseDto
{
    public int Capacity { get; init; }
    public int Count { get; init; }
    public List<HistoryPointDto> Points { get; init; } = new();
}

// ---- Запросы ----

public sealed record TickRequest(int Count);
public sealed record SetTaxRequest(string Name, double Rate);
public sealed record TreasuryRequest(string Action, decimal Amount);
public sealed record GiftRequest(int ResidentId, decimal Amount);
public sealed record CreateCartelRequest(string Name, decimal Multiplier);
public sealed record CartelJoinRequest(int CartelId, int BusinessId);
public sealed record CartelLeaveRequest(int BusinessId);
public sealed record UpdateGovernmentRequest
{
    public decimal? UtilityFeePerBusiness { get; init; }
    public decimal? UtilityFeePerResident { get; init; }
    public decimal? PropertyTaxPerBusiness { get; init; }
    public decimal? PerCapitaTaxPerResident { get; init; }
    public decimal? ResidentSubsidyPerTick { get; init; }
    public decimal? BusinessSubsidyPerTick { get; init; }
    public decimal? UnemploymentBenefit { get; init; }
    public decimal? OperatingCostMultiplier { get; init; }
    public decimal? MinimumWage { get; init; }
    public double? TechnologicalGrowthRate { get; init; }
    public decimal? BusinessCreationCost { get; init; }
    public double? ChildCostIncomeMultiplier { get; init; }
    public int? GovContractIntervalTicks { get; init; }
    public decimal? GovContractBudgetPerSector { get; init; }
    public int? MaxChildrenPerResident { get; init; }
    public int? MaxResidents { get; init; }
    public decimal? IncomeTaxFreeMinimum { get; init; }
    public decimal? IncomeTaxBracket10UpTo { get; init; }
    public decimal? IncomeTaxBracket15UpTo { get; init; }

}

public sealed record SetPriceControlRequest(string ResourceId, decimal? Floor, decimal? Ceiling);