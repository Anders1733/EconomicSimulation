namespace EconomicSimulation.Nucleus.Constants;

/// <summary>Дефолты бизнеса — единый источник истины для модели и для оценок жителей.</summary>
public static class BusinessConstants
{
    /// <summary>Базовый объём продукции на одного работника за тик.</summary>
    public const double DefaultBaseOutputPerWorker = 10.0;

    /// <summary>Постоянные издержки бизнеса за тик.</summary>
    public const decimal DefaultOperatingCost = 20m;

    /// <summary>Зарплата наёмного работника по умолчанию.</summary>
    public const decimal DefaultWorkerSalary = 10m;

    /// <summary>Цена продажи по умолчанию, пока её не установил создатель бизнеса.</summary>
    public const decimal DefaultSellingPrice = 8m;

    /// <summary>Минимально допустимая цена продажи (бизнес не может отдавать даром).</summary>
    public const decimal MinSellingPrice = 0.01m;

    /// <summary>Сколько тиков издержек бизнес держит как рабочий буфер.</summary>
    public const int WorkingCapitalReserveTicks = 2;

    /// <summary>Сколько владелец инвестирует в бизнес при старте (из своего кармана).</summary>
    public const decimal InitialBusinessInvestment = 50m;

    /// <summary>Максимум наёмных работников в одном бизнесе (для расширения).</summary>
    public const int MaxWorkerCountPerBusiness = 10;

    public const double DefaultQuality = 20.0;
    public const double DefaultQualityMinMultiplier = 0.85;
    public const double DefaultQualityMaxMultiplier = 1.15;
    /// <summary>Вклад образования (относительно 0.5) в качество: +0.3 при Education=1, -0.3 при 0.</summary>
    public const double QualityEducationImpact = 0.6;

    /// <summary>Вклад брака в качество: при DefectRate=0.5 качество падает на 0.3.</summary>
    public const double QualityDefectImpact = 0.6;
}