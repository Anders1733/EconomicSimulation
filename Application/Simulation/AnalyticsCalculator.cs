using EconomicSimulation.Domain;
using EconomicSimulation.Application.Simulation.Systems;

namespace EconomicSimulation.Application.Simulation;

/// <summary>
/// Аналитические метрики текущего состояния мира. Формулы покрыты
/// юнит-тестами (AnalyticsCalculatorTests).
/// </summary>
public static class AnalyticsCalculator
{
    /// <summary>
    /// Коэффициент Джини богатства жителей: 0 — равенство, 1 — максимальное
    /// неравенство. Классическая формула по отсортированному ряду:
    /// G = 2·Σ(i·xᵢ)/(n·Σx) − (n+1)/n.
    /// </summary>
    public static double Gini(World world)
    {
        var money = world.Residents.Select(r => r.Money).OrderBy(x => x).ToList();
        if (money.Count == 0) return 0.0;

        var sum = money.Sum();
        if (sum <= 0m) return 0.0;

        double weighted = 0.0;
        for (var i = 0; i < money.Count; i++)
            weighted += (i + 1) * (double)money[i];

        var n = money.Count;
        return (2.0 * weighted) / (n * (double)sum) - (n + 1.0) / n;
    }

    /// <summary>Доля безработных, % от всех жителей (жители без работы).</summary>
    public static double UnemploymentRate(World world) =>
        world.Residents.Count == 0
            ? 0.0
            : 100.0 * world.Residents.Count(r => r.CurrentJobId is null) / world.Residents.Count;

    /// <summary>
    /// Индекс Херфиндаля–Хиршмана рыночной концентрации (0…1): среднее по ресурсам
    /// сумм квадратов долей мощностей производителей. 1 — монополия на ресурс,
    /// ниже — конкурентнее. Ресурсы с нулевой суммарной мощностью не учитываются.
    /// </summary>
    public static double MarketHHI(World world)
    {
        double total = 0.0;
        var counted = 0;

        foreach (var resource in world.Resources)
        {
            var producers = world.Businesses
                .Where(b => b.ProducesResourceId == resource.Id)
                .ToList();
            if (producers.Count == 0) continue;

            var capacities = producers
                .Select(b => MarketEstimator.ProducerCapacity(world, b, resource))
                .ToList();
            var sumCapacity = capacities.Sum();
            if (sumCapacity <= 0) continue;

            double hhi = capacities.Select(c => c / sumCapacity).Sum(share => share * share);
            total += hhi;
            counted++;
        }

        return counted == 0 ? 0.0 : total / counted;
    }

    /// <summary>
    /// Уровень цен: среднее отношение рыночной цены к базовой по ресурсам,
    /// у которых есть производители. 1.0 — цены на базовом уровне.
    /// </summary>
    public static double PriceLevel(World world)
    {
        var ratios = world.Resources
            .Where(r => r.BasePrice > 0m && world.Businesses.Any(b => b.ProducesResourceId == r.Id))
            .Select(r =>
            {
                var avgPrice = world.Businesses
                    .Where(b => b.ProducesResourceId == r.Id)
                    .Average(b => b.SellingPrice);
                return (double)(avgPrice / r.BasePrice);
            })
            .ToList();

        return ratios.Count == 0 ? 1.0 : ratios.Average();
    }

    /// <summary>
    /// Точка истории за текущий тик: метрики мира, средние цены по ресурсам
    /// и балансы бизнесов (для графиков баланса каждого бизнеса).
    /// </summary>
    public static HistoryPoint BuildHistoryPoint(World world)
    {
        var prices = new Dictionary<string, double>();
        foreach (var resource in world.Resources)
        {
            var producers = world.Businesses
                .Where(b => b.ProducesResourceId == resource.Id)
                .ToList();
            if (producers.Count == 0) continue;
            prices[resource.Id] = (double)producers.Average(b => b.SellingPrice);
        }

        return new HistoryPoint
        {
            Tick = world.Tick,
            MoneySupply = world.TotalMoneySupply,
            UnemploymentRate = UnemploymentRate(world),
            Gini = Gini(world),
            PriceLevel = PriceLevel(world),
            Prices = prices,
            BusinessCash = world.Businesses.ToDictionary(b => b.Id, b => b.Cash)
        };
    }
}