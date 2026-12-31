namespace EconomicSimulation.Nucleus.State;

public sealed class ResourceDefinition
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Name { get; init; } = string.Empty;
    public ResourceType Type { get; init; }
    public decimal BasePrice { get; init; }
    public double RegenerationRate { get; init; }
    public double AvailableSupply { get; set; }
    public bool IsBasicConsumptionGood { get; init; }
    /// <summary>
    /// Как часто житель покупает этот ресурс (в тиках).
    /// 1 = каждый тик, 5 = раз в 5 тиков. Потребление стаггерируется по Id жителя.
    /// </summary>
    public int ConsumptionPeriodTicks { get; init; } = 1;
    /// <summary>Базовый объём продукции на одного работника за тик.</summary>
    public double OutputPerWorker { get; init; } = 10.0;

    /// <summary>
    /// Рецепт: какие ресурсы и в каком количестве тратятся на единицу продукции.
    /// Пустой список — добыча / производство «из пустоты».
    /// </summary>
    public IReadOnlyList<RecipeInput> Inputs { get; init; } = Array.Empty<RecipeInput>();
}