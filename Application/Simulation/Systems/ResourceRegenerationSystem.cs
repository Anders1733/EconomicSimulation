using EconomicSimulation.Domain;

namespace EconomicSimulation.Application.Simulation.Systems;

/// <summary>
/// Регенерация мирового запаса ресурсов каждый тик. Добывающиеся ресурсы
/// (без рецепта) с RegenerationRate > 0 восстанавливают запас; невозобновляемые
/// (например, железо, rate 0) не восстанавливаются и истощаются добычей
/// в ProductionSystem. Ресурсы с рецептом мирового запаса не имеют — пропускаются.
/// Изменения запаса не журналируются — видны в колонке «Запас мира» вкладки ресурсов.
/// </summary>
public sealed class ResourceRegenerationSystem : IWorldSystem
{
    public void Run(World world)
    {
        foreach (var resource in world.Resources)
        {
            if (resource.Inputs.Count > 0) continue;       // ресурс с рецептом — запаса нет
            if (resource.RegenerationRate <= 0) continue;  // невозобновляемый — не восстанавливается
            resource.AvailableSupply += resource.RegenerationRate;
        }
    }
}