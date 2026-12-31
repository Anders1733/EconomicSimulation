using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;

namespace EconomicSimulation.Nucleus.Engine.Systems;

/// <summary>
/// Динамическое ценообразование (tâtonnement): каждый тик скорректировать цены
/// ресурсов по соотношению спроса и предложения. Избыточный спрос → цена растёт,
/// избыток → падает. Цена свободна в коридоре вокруг базовой цены, при этом
/// гос-пороги/потолки имеют приоритет. Участники картелей держат картельную цену
/// (её выставляет PriceControlSystem) и рыночной корректировке не подлежат.
/// Система не двигает деньги — денежный инвариант не затрагивается.
/// </summary>
public sealed class MarketPriceSystem : IWorldSystem
{
    public void Run(World world)
    {
        foreach (var resource in world.Resources)
        {
            var producers = world.Businesses
                .Where(b => b.ProducesResourceId == resource.Id)
                .ToList();
            if (producers.Count == 0) continue;

            // Предложение — склад производителей после продаж этого тика.
            var supply = producers.Sum(b => b.Inventory.GetValueOrDefault(resource.Id));
            var demand = MarketEstimator.EstimateDemand(world, resource);

            // Избыточный спрос: > 0 — дефицит, < 0 — профицит.
            double excess;
            if (demand <= 0)
                excess = supply > 0 ? -1.0 : 0.0;   // никто не покупает — цена вниз
            else
                excess = Math.Clamp((demand - supply) / demand, -1.0, 1.0);

            if (Math.Abs(excess) < 1e-9) continue;  // равновесие — цена не трогаем

            foreach (var biz in producers)
            {
                if (biz.CartelId is not null) continue; // картельная цена главнее рынка

                var newPrice = biz.SellingPrice
                             * (decimal)(1.0 + EconomyConstants.PriceAdjustmentRate * excess);

                // Коридор вокруг базовой цены.
                var min = resource.BasePrice * (decimal)EconomyConstants.PriceBandMinFactor;
                var max = resource.BasePrice * (decimal)EconomyConstants.PriceBandMaxFactor;
                newPrice = Math.Clamp(newPrice, min, max);

                // Государство имеет приоритет над рынком.
                var gov = world.Government;
                if (gov.ResourcePriceFloor.TryGetValue(resource.Id, out var floor))
                    newPrice = Math.Max(newPrice, floor);
                if (gov.ResourcePriceCeiling.TryGetValue(resource.Id, out var ceiling))
                    newPrice = Math.Min(newPrice, ceiling);

                // Округляем до 4 знаков: (decimal) из double-корректировки тащит
                // двойной мусор в цену — в симуляции он бессмысленен.
                biz.SellingPrice = Math.Max(BusinessConstants.MinSellingPrice,
                    Math.Round(newPrice, 4, MidpointRounding.ToEven));
            }
        }
    }

}