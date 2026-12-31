namespace EconomicSimulation.Nucleus.Constants;

public static class JobMarketConstants
{
    /// <summary>На сколько новая зарплата должна превышать текущую, чтобы работник сменил место.</summary>
    public const decimal JobSwitchSalaryThreshold = 1.1m;

    // Reservation wage
    public const double ReservationStabilityWeight = 0.20;   // Stability ↑ → выше запросы
    public const double ReservationRiskWeight = 0.10;   // Risk ↑ → ниже запросы

    // Авто-повышение зарплаты для незаполненной вакансии
    public const int WageRaiseIntervalTicks = 5;
    public const decimal WageRaisePercent = 0.10m;

    // Найм/увольнение по марже (value работника vs salary)
    public const decimal HireProfitMargin = 0.05m;   // value ≥ salary × (1 + 0.05) — нанимаем
    public const decimal FireProfitMargin = 0.05m;   // value <  salary × (1 − 0.05) — увольняем

    // Переманивание работников (JobMarketSystem.PoachWorkers)
    /// <summary>Потолок предложения при переманивании относительно текущей зарплаты —
    /// защита от бесконечного торга: шаг ставки ограничен.</summary>
    public const decimal PoachSalaryCapMultiplier = 1.3m;
    /// <summary>После переманивания работник недоступен для переманивания это число тиков.</summary>
    public const int PoachCooldownTicks = 10;
    /// <summary>Сколько переманиваний максимум на бизнес за тик.</summary>
    public const int MaxPoachesPerBusinessPerTick = 1;

    /// <summary>Карьерная защита: работник не увольняется в первые N тиков после найма
    /// (стабилизация занятости против текучки кадров).</summary>
    public const int TenureProtectionTicks = 10;
}