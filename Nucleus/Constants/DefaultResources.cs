using EconomicSimulation.Nucleus.State;

namespace EconomicSimulation.Nucleus.Constants;

/// <summary>
/// Каталог ресурсов по умолчанию. Единый источник истины для стартового мира.
/// Рецепт задаётся через <see cref="ResourceDefinition.Inputs"/>.
/// </summary>
public static class DefaultResources
{
    public static List<ResourceDefinition> Create() => new()
    {
        new ResourceDefinition
        {
            Id = "food",
            Name = "Еда",
            Type = ResourceType.Renewable,
            BasePrice = 8m,
            AvailableSupply = 1000,
            RegenerationRate = 25.0,   // возобновляемый — запас восстанавливается на 25 ед./тик
            IsBasicConsumptionGood = true,
            ConsumptionPeriodTicks = 1,
            OutputPerWorker = 10.0,
            Inputs = Array.Empty<RecipeInput>()
        },
        new ResourceDefinition
        {
            Id = "wood",
            Name = "Древесина",
            Type = ResourceType.Renewable,
            BasePrice = 5m,
            AvailableSupply = 500,
            RegenerationRate = 20.0,   // возобновляемый — запас восстанавливается на 20 ед./тик
            OutputPerWorker = 10.0,
            Inputs = Array.Empty<RecipeInput>()
        },
        new ResourceDefinition
        {
            Id = "boards",
            Name = "Доски",
            Type = ResourceType.Renewable,
            BasePrice = 12m,
            AvailableSupply = 0,
            OutputPerWorker = 8.0,
            Inputs = new[] { new RecipeInput("wood", 2.0) }   // 2 древесины → 1 доска
        },
        new ResourceDefinition
        {
            Id = "furniture",
            Name = "Мебель",
            Type = ResourceType.Renewable,
            BasePrice = 60m,
            AvailableSupply = 0,
            IsBasicConsumptionGood = true,
            ConsumptionPeriodTicks = 10,
            OutputPerWorker = 2.0,
            Inputs = new[] { new RecipeInput("boards", 3.0) }
        },
        new ResourceDefinition
        {
            Id = "iron",
            Name = "Железо",
            Type = ResourceType.NonRenewable,
            BasePrice = 15m,
            AvailableSupply = 300,
            RegenerationRate = 0.0,    // невозобновляемый — не восстанавливается, истощается добычей
            OutputPerWorker = 5.0,
            Inputs = Array.Empty<RecipeInput>()
        },
        new ResourceDefinition
        {
            Id = "dishes",
            Name = "Посуда",
            Type = ResourceType.Renewable,
            BasePrice = 50m,
            AvailableSupply = 0,
            IsBasicConsumptionGood = true,
            ConsumptionPeriodTicks = 5,
            OutputPerWorker = 3.0,
            Inputs = new[] { new RecipeInput("iron", 1.0) }
        }
    };
}