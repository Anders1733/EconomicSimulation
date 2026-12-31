using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Constants;

namespace EconomicSimulation.Application.Simulation.Systems;

/// <summary>
/// Каждый тик: пересчитывает цены картелей и применяет государственные
/// ценовые ограничения (floor/ceiling). Государство имеет приоритет над картелями.
/// </summary>
public sealed class PriceControlSystem : IWorldSystem
{
    public void Run(World world)
    {
        // 1. Картели выставляют свои цены
        foreach (var cartel in world.Cartels)
            cartel.ApplyPricing(world);

        // 2. Государство ограничивает
        var gov = world.Government;
        foreach (var biz in world.Businesses)
        {
            var rid = biz.ProducesResourceId;

            if (gov.ResourcePriceFloor.TryGetValue(rid, out var floor))
                biz.SellingPrice = Math.Max(biz.SellingPrice, floor);

            if (gov.ResourcePriceCeiling.TryGetValue(rid, out var ceiling))
                biz.SellingPrice = Math.Min(biz.SellingPrice, ceiling);

            biz.SellingPrice = Math.Max(BusinessConstants.MinSellingPrice, biz.SellingPrice);
        }
    }
}