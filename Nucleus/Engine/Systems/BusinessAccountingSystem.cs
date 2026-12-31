using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using EconomicSimulation.Nucleus.Money;

namespace EconomicSimulation.Nucleus.Engine.Systems;

public sealed class BusinessAccountingSystem : IWorldSystem
{
    public void Run(World world)
    {
        var gov = world.Government;
        var businessIncomeTaxRate = gov.GetRate("BusinessIncomeTax");
        var bankrupt = new List<Business>();

        foreach (var biz in world.Businesses)
        {
            var hadShortfall = biz.WageShortfall;
            biz.WageShortfall = false;
            var ownerFunded = biz.OwnerFundedThisTick;
            biz.OwnerFundedThisTick = false;
            var injected = false;

            var bizAccount = AccountIds.Business(biz.Id);
            var effectiveOpex = biz.OperatingCost * gov.OperatingCostMultiplier;
            var utility = gov.UtilityFeePerBusiness;
            var propertyTax = gov.PropertyTaxPerBusiness;
            var obligations = effectiveOpex + utility + propertyTax;

            // 1. Если бизнес не покрывает обязательства — просим владельца.
            if (biz.Cash < obligations)
            {
                var owner = world.GetResident(biz.OwnerId);
                if (owner is not null && owner.Money > 0m)
                {
                    var needed = obligations - biz.Cash;
                    var transferred = world.Transfer(AccountIds.Resident(owner.Id), bizAccount,
                        needed, MoneyReason.OwnerInjection, nameof(BusinessAccountingSystem));
                    if (transferred > 0m) injected = true;
                }
            }

            // 2. Opex → Treasury (госмонополия: логистика, электричество, вода)
            if (effectiveOpex > 0m)
            {
                var paid = world.Transfer(bizAccount, AccountIds.Government,
                    effectiveOpex, MoneyReason.Opex, nameof(BusinessAccountingSystem));
                if (paid < effectiveOpex) hadShortfall = true;
            }

            // 3. Utility → Treasury
            if (utility > 0m)
            {
                var paid = world.Transfer(bizAccount, AccountIds.Government,
                    utility, MoneyReason.Utility, nameof(BusinessAccountingSystem));
                if (paid < utility) hadShortfall = true;
            }

            // 4. Property tax → Treasury
            if (propertyTax > 0m)
            {
                var paid = world.Transfer(bizAccount, AccountIds.Government,
                    propertyTax, MoneyReason.PropertyTax, nameof(BusinessAccountingSystem));
                if (paid < propertyTax) hadShortfall = true;
            }

            // 5. Дивиденды (только если здоров)
            if (!hadShortfall && biz.DistressLevel == 0)
            {
                var reserve = ComputeReserve(biz, gov);
                if (biz.Cash > reserve)
                {
                    var dividend = biz.Cash - reserve;
                    var owner = world.GetResident(biz.OwnerId);
                    if (owner is not null)
                    {
                        // 5a. Налог на прибыль бизнеса (корпоративный) — на весь дивиденд.
                        var bizTax = dividend * businessIncomeTaxRate;
                        var afterBizTax = dividend - bizTax;

                        // 5b. Подоходный налог владельца здесь больше не удерживается:
                        //     он платится ежемесячно в TaxSystem (прогрессивная шкала).
                        //     Дивиденд целиком идёт в «доход месяца» владельца.
                        if (bizTax > 0m)
                            world.Transfer(bizAccount, AccountIds.Government,
                                bizTax, MoneyReason.BusinessIncomeTax, nameof(BusinessAccountingSystem));
                        if (afterBizTax > 0m)
                        {
                            world.Transfer(bizAccount, AccountIds.Resident(owner.Id),
                                afterBizTax, MoneyReason.Dividend, nameof(BusinessAccountingSystem));
                            owner.IncomeSinceLastTax += afterBizTax;
                        }
                    }
                }
            }

            // 6. Distress tracking
            if (hadShortfall)
            {
                biz.DistressLevel++;
                if (biz.DistressLevel >= BankruptcyConstants.GraceTicks)
                    bankrupt.Add(biz);
                biz.ProfitStreak = 0;
            }
            else
            {
                biz.DistressLevel = 0;
                // Прибыльный стрик растёт только без инъекций владельца (своих и из Accounting) и без шортфолла.
                biz.ProfitStreak = (!injected && !ownerFunded) ? biz.ProfitStreak + 1 : 0;
            }
        }

        if (!world.Debug.DisableBankruptcy)
        {
            foreach (var biz in bankrupt)
                ProcessBankruptcy(world, biz);
        }


    }

    private static decimal ComputeReserve(Business biz, Government gov)
    {
        var wages = biz.WorkerJobs.Where(j => j.WorkerId.HasValue).Sum(j => j.Salary);
        var tickCosts = wages
                        + biz.OperatingCost * gov.OperatingCostMultiplier
                        + gov.UtilityFeePerBusiness
                        + gov.PropertyTaxPerBusiness;
        return tickCosts * BusinessConstants.WorkingCapitalReserveTicks;
    }

    private static void ProcessBankruptcy(World world, Business biz)
    {
        var owner = world.GetResident(biz.OwnerId);

        if (biz.Cash > 0m && owner is not null)
            world.Transfer(AccountIds.Business(biz.Id), AccountIds.Resident(owner.Id),
                biz.Cash, MoneyReason.BankruptcyLiquidation, nameof(BusinessAccountingSystem));

        foreach (var job in biz.Jobs)
        {
            if (job.WorkerId is int wid)
            {
                var worker = world.GetResident(wid);
                if (worker is not null)
                {
                    worker.CurrentJobId = null;
                    worker.IsLookingForJob = true;
                }
            }
        }

        if (owner is not null)
            owner.OwnedBusinessIds.Remove(biz.Id);

        world.Businesses.Remove(biz);
    }
}