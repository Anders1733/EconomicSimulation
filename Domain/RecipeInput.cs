namespace EconomicSimulation.Domain;

/// <summary>
/// Один ингредиент рецепта: сколько единиц ресурса тратится на одну единицу продукта.
/// </summary>
public sealed record RecipeInput(string ResourceId, double AmountPerOutput);