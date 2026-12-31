using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Money;

namespace EconomicSimulation.Application.Simulation.Systems;

public sealed class SubsidySystem : IWorldSystem
{
    public void Run(World world)
    {
        PayUniversalSubsidy(world);
        PayUnemploymentBenefit(world);
        PayBusinessSubsidy(world);
    }

    private static void PayUniversalSubsidy(World world)
    {
        var gov = world.Government;
        if (gov.ResidentSubsidyPerTick <= 0m || world.Residents.Count == 0) return;

        var total = gov.ResidentSubsidyPerTick * world.Residents.Count;
        if (gov.Treasury < total) return;

        foreach (var r in world.Residents)
            world.Transfer(AccountIds.Government, AccountIds.Resident(r.Id),
                gov.ResidentSubsidyPerTick, MoneyReason.Subsidy, nameof(SubsidySystem));
    }

    private static void PayUnemploymentBenefit(World world)
    {
        var gov = world.Government;
        if (gov.UnemploymentBenefit <= 0m) return;

        var unemployed = world.Residents.Where(r => r.CurrentJobId is null).ToList();
        if (unemployed.Count == 0) return;

        var total = gov.UnemploymentBenefit * unemployed.Count;
        if (gov.Treasury < total) return;

        foreach (var r in unemployed)
            world.Transfer(AccountIds.Government, AccountIds.Resident(r.Id),
                gov.UnemploymentBenefit, MoneyReason.UnemploymentBenefit, nameof(SubsidySystem));
    }

    private static void PayBusinessSubsidy(World world)
    {
        var gov = world.Government;
        if (gov.BusinessSubsidyPerTick <= 0m || world.Businesses.Count == 0) return;

        var total = gov.BusinessSubsidyPerTick * world.Businesses.Count;
        if (gov.Treasury < total) return;

        foreach (var biz in world.Businesses)
            world.Transfer(AccountIds.Government, AccountIds.Business(biz.Id),
                gov.BusinessSubsidyPerTick, MoneyReason.BusinessSubsidy, nameof(SubsidySystem));
    }
}