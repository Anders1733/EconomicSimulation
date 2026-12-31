using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Money;

namespace EconomicSimulation.Nucleus.Engine.Systems;

/// <summary>
/// Если бизнесу не хватает на зарплаты + обязательства, владелец добирает
/// разницу со своего личного счёта (в пределах доступных средств).
/// Запускается после Consumption (выручка уже получена), до WageSystem.
/// </summary>
public sealed class OwnerFundingSystem : IWorldSystem
{
    public void Run(World world)
    {
        var gov = world.Government;

        // Сначала спасаем более дистрессовые / более бедные бизнесы.
        var ordered = world.Businesses
            .OrderByDescending(b => b.DistressLevel)
            .ThenBy(b => b.Cash)
            .ToList();

        foreach (var biz in ordered)
        {
            var bizAccount = AccountIds.Business(biz.Id);

            var wages = biz.WorkerJobs
                .Where(j => j.WorkerId.HasValue)
                .Sum(j => j.Salary);

            var effectiveOpex = biz.OperatingCost * gov.OperatingCostMultiplier;
            var obligations = effectiveOpex
                              + gov.UtilityFeePerBusiness
                              + gov.PropertyTaxPerBusiness;

            var needed = wages + obligations;
            if (biz.Cash >= needed) continue;

            var owner = world.GetResident(biz.OwnerId);
            if (owner is null || owner.Money <= 0m) continue;

            var deficit = needed - biz.Cash;
            var transferred = world.Transfer(
                AccountIds.Resident(owner.Id), bizAccount,
                deficit, MoneyReason.OwnerInjection, nameof(OwnerFundingSystem));

            if (transferred > 0m)
            {
                biz.OwnerFundedThisTick = true;
                biz.ProfitStreak = 0;
            }
        }
    }
}