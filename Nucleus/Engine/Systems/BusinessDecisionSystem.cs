using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using EconomicSimulation.Nucleus.Money;

namespace EconomicSimulation.Nucleus.Engine.Systems;

public sealed class BusinessDecisionSystem : IWorldSystem
{
    public void Run(World world)
    {
        if (world.Debug.DisableBusinessDecisions) return;
        CloseDistressed(world);
        ExpandProfitable(world);
        TryOpenNew(world);
    }

    // ---------- Закрытие ----------

    private static void CloseDistressed(World world)
    {
        var toClose = world.Businesses
            .Where(b => b.DistressLevel >= BankruptcyConstants.VoluntaryCloseDistressLevel)
            .ToList();

        foreach (var biz in toClose)
        {
            var owner = world.GetResident(biz.OwnerId);
            if (owner is not null && biz.Cash > 0m)
                world.Transfer(AccountIds.Business(biz.Id), AccountIds.Resident(owner.Id),
                    biz.Cash, MoneyReason.BankruptcyLiquidation, nameof(BusinessDecisionSystem));

            foreach (var job in biz.Jobs)
            {
                if (job.WorkerId is int wid && wid != biz.OwnerId)
                {
                    var w = world.GetResident(wid);
                    if (w is not null)
                    {
                        w.CurrentJobId = null;
                        w.IsLookingForJob = true;
                    }
                }
            }

            if (owner is not null)
            {
                owner.OwnedBusinessIds.Remove(biz.Id);
                // Владелец мог работать в другом своём бизнесе — не трогаем его CurrentJobId.
                if (owner.CurrentJobId is int cj && biz.Jobs.Any(j => j.Id == cj))
                {
                    owner.CurrentJobId = null;
                    owner.IsLookingForJob = true;
                }
            }

            world.Businesses.Remove(biz);
        }
    }

    // ---------- Расширение штата ----------

    private static void ExpandProfitable(World world)
    {
        foreach (var biz in world.Businesses)
        {
            if (biz.DistressLevel > 0)
            {
                biz.ProfitStreak = 0;
                continue;
            }
            if (biz.ProfitStreak < BusinessDecisionConstants.ExpansionProfitTicks)
                continue;
            // Есть незакрытая вакансия — сначала нужно её закрыть.
            if (biz.WorkerJobs.Any(j => j.IsVacant))
                continue;
            if (biz.TargetWorkerCount >= BusinessConstants.MaxWorkerCountPerBusiness)
                continue;
            // На всякий случай: если Target уже больше, чем фактических job, не расширяем.
            if (biz.WorkerJobs.Count() < biz.TargetWorkerCount)
                continue;

            biz.TargetWorkerCount++;
            biz.ProfitStreak = 0;

            var salary = Math.Max(BusinessConstants.DefaultWorkerSalary, world.Government.MinimumWage);
            biz.Jobs.Add(new Job
            {
                Id = world.NextJobId++,
                BusinessId = biz.Id,
                WorkerId = null,
                Salary = salary,
                IsOwnerJob = false
            });
        }
    }

    // ---------- Открытие новых ----------

    private static void TryOpenNew(World world)
    {
        if (world.Resources.Count == 0) return;

        // Предрасчёт дефицита по каждому ресурсу (запас мощности минус спрос).
        var deficit = new Dictionary<string, double>();
        foreach (var res in world.Resources)
        {
            var (supply, demand) = EstimateMarket(world, res);
            deficit[res.Id] = demand - supply;
        }

        foreach (var resident in world.Residents)
        {
            // Антимонополия: не чаще одного открытия бизнеса за кулдаун.
            if (resident.LastOpenedBusinessTick is int opened &&
                world.Tick - opened < BusinessDecisionConstants.BusinessOpenCooldownTicks)
                continue;

            // Лимит владения — по одному бизнесу на тип производства:
            // повтор в той же сфере отсекается ниже через ownedResources.
            if (resident.Money < world.Government.BusinessCreationCost)
                continue;

            // Ресурсы, где у жителя уже есть бизнес — чтобы не открывать в той же сфере.
            var ownedResources = resident.OwnedBusinessIds
                .Select(id => world.GetBusiness(id)?.ProducesResourceId)
                .Where(rid => rid is not null)
                .ToHashSet();

            ResourceDefinition? bestResource = null;
            double bestDeficit = 0;

            foreach (var res in world.Resources)
            {
                if (ownedResources.Contains(res.Id)) continue;
                if (deficit[res.Id] <= 0) continue;

                var expectedOutput = res.OutputPerWorker
                                     * resident.WorkEfficiency
                                     * (1.0 - resident.DefectRate);
                if (expectedOutput <= 0) continue;

                var expectedRevenue = (decimal)expectedOutput * res.BasePrice;

                var inputCostPerOutput = 0m;
                foreach (var input in res.Inputs)
                {
                    var inputRes = world.GetResource(input.ResourceId);
                    var inputPrice = inputRes?.BasePrice ?? 0m;
                    inputCostPerOutput += (decimal)input.AmountPerOutput * inputPrice;
                }

                var expectedCosts = BusinessConstants.DefaultOperatingCost
                                    * world.Government.OperatingCostMultiplier
                                    + world.Government.UtilityFeePerBusiness
                                    + world.Government.PropertyTaxPerBusiness
                                    + (decimal)expectedOutput * inputCostPerOutput;

                var expectedProfit = expectedRevenue - expectedCosts;
                if (expectedProfit <= 0) continue;

                var currentIncome = 0m;
                if (resident.CurrentJobId is int jobId)
                    currentIncome = world.GetJob(jobId)?.Salary ?? 0m;

                var requiredPremium = currentIncome * (decimal)(
                    BusinessDecisionConstants.RequiredPremiumBase
                    + BusinessDecisionConstants.RequiredPremiumWeight * resident.Personality[Personality.TraitAmbition]);

                var riskDiscount = (decimal)(
                    BusinessDecisionConstants.RiskDiscountBase
                    + BusinessDecisionConstants.RiskDiscountWeight * resident.Personality[Personality.TraitRisk]);

                if (expectedProfit * riskDiscount <= requiredPremium) continue;

                if (deficit[res.Id] > bestDeficit)
                {
                    bestDeficit = deficit[res.Id];
                    bestResource = res;
                }
            }

            if (bestResource is null) continue;

            StartBusiness(world, resident, bestResource);

            // Учитываем нового производителя в дефиците этого тика.
            var newOutput = bestResource.OutputPerWorker
                            * resident.WorkEfficiency
                            * (1.0 - resident.DefectRate);
            deficit[bestResource.Id] -= newOutput;
        }
    }

    // ---------- Оценка рынка ----------

    /// <summary>
    /// Мощность (supply) и спрос (demand) ресурса — формулы вынесены в MarketEstimator
    /// (единый источник истины, общий с MarketPriceSystem).
    /// </summary>
    private static (double supply, double demand) EstimateMarket(World world, ResourceDefinition res)
        => (MarketEstimator.EstimateSupply(world, res), MarketEstimator.EstimateDemand(world, res));

    // ---------- Старт бизнеса ----------

    private static void StartBusiness(World world, Resident owner, ResourceDefinition resource)
    {
        // Уйти со старой работы (включая owner-job в другом своём бизнесе).
        if (owner.CurrentJobId is int oldJobId)
        {
            var oldJob = world.GetJob(oldJobId);
            if (oldJob is not null && oldJob.WorkerId == owner.Id)
            {
                oldJob.WorkerId = null;
                oldJob.VacantTicks = 0;
            }
        }

        var avgQuality = world.Businesses
            .Where(b => b.ProducesResourceId == resource.Id)
            .Select(b => b.Quality)
            .DefaultIfEmpty(BusinessConstants.DefaultQuality)
            .Average();

        var biz = new Business
        {
            Id = world.NextBusinessId++,
            Name = $"{owner.LastName} {resource.Name} Co.",
            OwnerId = owner.Id,
            ProducesResourceId = resource.Id,
            SellingPrice = resource.BasePrice,
            Cash = 0m,
            TargetWorkerCount = 1,
            CreatedTick = world.Tick   // возраст бизнеса считаем от этого тика
            // Quality не задаём здесь — вычислим после добавления jobs
        };

        var ownerJob = new Job
        {
            Id = world.NextJobId++,
            BusinessId = biz.Id,
            WorkerId = owner.Id,
            Salary = 0m,
            IsOwnerJob = true
        };

        var workerJob = new Job
        {
            Id = world.NextJobId++,
            BusinessId = biz.Id,
            WorkerId = null,
            Salary = Math.Max(BusinessConstants.DefaultWorkerSalary, world.Government.MinimumWage),
            IsOwnerJob = false
        };

        biz.Jobs.Add(ownerJob);
        biz.Jobs.Add(workerJob);

        world.Businesses.Add(biz);
        owner.OwnedBusinessIds.Add(biz.Id);
        owner.CurrentJobId = ownerJob.Id;
        owner.IsLookingForJob = false;

        // Качество — из характеристик владельца (он уже в FilledJobs).
        biz.Quality = BusinessConstants.DefaultQuality
                      * world.TechLevel
                      * QualitySystem.ComputeFactor(world, biz);

        world.Transfer(AccountIds.Resident(owner.Id), AccountIds.Business(biz.Id),
            world.Government.BusinessCreationCost,
            MoneyReason.BusinessInvestment, nameof(BusinessDecisionSystem));

        owner.LastOpenedBusinessTick = world.Tick;   // старт кулдауна открытия (антимонополия)
    }
}