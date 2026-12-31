using EconomicSimulation.Nucleus.Constants;

namespace EconomicSimulation.Nucleus.State;

public sealed class Business
{
    public int Id { get; init; }
    public string Name { get; set; } = string.Empty;
    public int OwnerId { get; init; }
    public decimal Cash { get; set; }                       // реальный баланс
    public int DistressLevel { get; set; }                  // тиков подряд с дефицитом
    public bool WageShortfall { get; set; }                 // WageSystem выставил, AccountingSystem сбросит
    public int TargetWorkerCount { get; set; } = 1;         // желаемое число наёмных работников
    public double Quality { get; set; } = BusinessConstants.DefaultQuality;

    public IEnumerable<Job> FilledJobs => Jobs.Where(j => j.WorkerId.HasValue);
    public IEnumerable<Job> WorkerJobs => Jobs.Where(j => !j.IsOwnerJob);
    public string ProducesResourceId { get; init; } = string.Empty;

    /// <summary>Базовый объём продукции на одного работника за тик.</summary>
    public double BaseOutputPerWorker { get; init; } = BusinessConstants.DefaultBaseOutputPerWorker;

    /// <summary>Постоянные издержки за тик (не зависят от числа работников).</summary>
    public decimal OperatingCost { get; init; } = BusinessConstants.DefaultOperatingCost;

    public decimal SellingPrice { get; set; } = BusinessConstants.DefaultSellingPrice;

    public int? CartelId { get; set; }

    public List<Job> Jobs { get; } = new();

    /// <summary>Склад: resourceId -> количество.</summary>
    public Dictionary<string, double> Inventory { get; } = new();
    /// <summary>Сколько тиков подряд бизнес был прибыльным (без инъекций и шортфоллов).</summary>
    public int ProfitStreak { get; set; }
    /// <summary>Владелец докинул денег в этом тике — для сброса ProfitStreak.</summary>
    public bool OwnerFundedThisTick { get; set; }

    /// <summary>Тик создания бизнеса (возраст = текущий тик − CreatedTick).
    /// Для legacy-сохранений (колонки не было) при загрузке проставляется текущий тик.</summary>
    public int CreatedTick { get; set; }
}