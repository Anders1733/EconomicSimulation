using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using EconomicSimulation.Nucleus.Money;

namespace EconomicSimulation.Nucleus.Engine.Systems;

public sealed class TaxSystem : IWorldSystem
{
    public void Run(World world)
    {
        var gov = world.Government;
        var utility = gov.UtilityFeePerResident;
        var perCapita = gov.PerCapitaTaxPerResident;

        // 1. Абсолютные сборы — каждый тик.
        if (utility > 0m || perCapita > 0m)
        {
            foreach (var resident in world.Residents)
            {
                var resAccount = AccountIds.Resident(resident.Id);

                if (utility > 0m)
                    world.Transfer(resAccount, AccountIds.Government,
                        utility, MoneyReason.Utility, nameof(TaxSystem));
                if (perCapita > 0m)
                    world.Transfer(resAccount, AccountIds.Government,
                        perCapita, MoneyReason.PerCapitaTax, nameof(TaxSystem));
            }
        }

        // 2. Подоходный налог — прогрессивная шкала, раз в TaxConstants.IncomeTaxSettlementPeriodTicks
        //    тиков («месяц»): база = заработанный доход (зарплата + дивиденды), накопленный
        //    с последней уплаты. Зарплаты и дивиденды платятся валом (WageSystem /
        //    BusinessAccountingSystem), доход копится в Resident.IncomeSinceLastTax.
        if (world.Tick % TaxConstants.IncomeTaxSettlementPeriodTicks == 0)
        {
            foreach (var resident in world.Residents)
            {
                var tax = TaxConstants.IncomeTaxFor(resident.IncomeSinceLastTax,
                    gov.IncomeTaxFreeMinimum, gov.IncomeTaxBracket10UpTo, gov.IncomeTaxBracket15UpTo);
                if (tax > 0m)
                    world.Transfer(AccountIds.Resident(resident.Id), AccountIds.Government,
                        tax, MoneyReason.IncomeTax, nameof(TaxSystem));
                resident.IncomeSinceLastTax = 0m;   // «месяц» закрыт
            }
        }
    }
}