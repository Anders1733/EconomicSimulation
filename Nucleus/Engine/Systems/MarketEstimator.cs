using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;

namespace EconomicSimulation.Nucleus.Engine.Systems;

/// <summary>
/// Общие рыночные оценки — единый источник истины для формул спроса/предложения,
/// которыми пользуются BusinessDecisionSystem (куда открывать бизнесы)
/// и MarketPriceSystem (какие цены корректировать).
/// </summary>
public static class MarketEstimator
{
    /// <summary>
    /// Спрос на ресурс за тик: потребление жителями (базовые блага,
    /// с учётом ConsumptionPeriodTicks) + потребность бизнесов
    /// в нём как ингредиенте.
    /// </summary>
    public static double EstimateDemand(World world, ResourceDefinition resource)
    {
        double demand = 0;

        if (resource.IsBasicConsumptionGood)
        {
            var period = Math.Max(1, resource.ConsumptionPeriodTicks);
            demand += world.Residents.Count * EconomyConstants.ConsumptionPerResident / period;
        }

        foreach (var biz in world.Businesses)
        {
            var bizRes = world.GetResource(biz.ProducesResourceId);
            if (bizRes is null || bizRes.Inputs.Count == 0) continue;

            foreach (var input in bizRes.Inputs)
            {
                if (input.ResourceId != resource.Id) continue;

                foreach (var job in biz.FilledJobs)
                {
                    var w = world.GetResident(job.WorkerId!.Value);
                    if (w is null) continue;
                    var output = bizRes.OutputPerWorker * w.WorkEfficiency * (1.0 - w.DefectRate);
                    demand += output * input.AmountPerOutput;
                }
            }
        }

        return demand;
    }

    /// <summary>
    /// Производственная мощность ресурса: суммарный выход всех занятых
    /// работников всех производителей.
    /// </summary>
    public static double EstimateSupply(World world, ResourceDefinition resource) =>
        world.Businesses
            .Where(b => b.ProducesResourceId == resource.Id)
            .Select(b => ProducerCapacity(world, b, resource))
            .Sum();

    /// <summary>
    /// Производственная мощность одного бизнесa: суммарный выход всех
    /// его занятых работников. Используется и в оценке рынка, и в HHI.
    /// </summary>
    public static double ProducerCapacity(World world, Business biz, ResourceDefinition resource)
    {
        double capacity = 0;
        foreach (var job in biz.FilledJobs)
        {
            var worker = world.GetResident(job.WorkerId!.Value);
            if (worker is null) continue;
            capacity += resource.OutputPerWorker * worker.WorkEfficiency * (1.0 - worker.DefectRate);
        }
        return capacity;
    }
}