using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Money;

namespace EconomicSimulation.Application.Simulation.Systems;

/// <summary>
/// Госзаказ: раз в GovContractIntervalTicks государство закупает ресурсы у производителей
/// из казны (бюджет на сектор делится между производителями этого сектора). Это гарантированный
/// спрос: бизнесы выживают, платят зарплаты, текучка кадров ниже — основная движуха в мире
/// инициируется государством.
/// Казна ограничена остатком Government.Treasury — World.Transfer клампит автоматически,
/// поэтому при пустой казне закупка сжимается. Списание складов зеркалит ConsumptionSystem
/// и пишется в ресурсный журнал (SaleToGovernment).
/// </summary>
public sealed class GovContractsSystem : IWorldSystem
{
    public void Run(World world)
    {
        var gov = world.Government;
        var interval = gov.GovContractIntervalTicks;
        if (interval <= 0) return;
        if (world.Tick % interval != 0) return;

        var budget = gov.GovContractBudgetPerSector;
        if (budget <= 0m) return;

        foreach (var res in world.Resources)
        {
            var producers = world.Businesses
                .Where(b => b.ProducesResourceId == res.Id && b.Inventory.GetValueOrDefault(res.Id) > 0)
                .ToList();
            if (producers.Count == 0) continue;

            var budgetEach = budget / producers.Count;

            foreach (var biz in producers)
            {
                var price = biz.SellingPrice;
                if (price <= 0m) continue;

                var stock = biz.Inventory.GetValueOrDefault(res.Id);
                var wanted = Math.Min((decimal)stock, budgetEach / price);
                if (wanted <= 0m) continue;

                var paid = world.Transfer(AccountIds.Government, AccountIds.Business(biz.Id),
                    wanted * price, MoneyReason.GovProcurement, nameof(GovContractsSystem));
                if (paid <= 0m) continue;

                var purchased = paid / price;
                biz.Inventory[res.Id] = Math.Max(0, stock - (double)purchased);

                world.ResourceLedger.Record(new ResourceLedgerEntry(
                    world.Tick, biz.Id, res.Id, -(double)purchased,
                    ResourceReason.SaleToGovernment, nameof(GovContractsSystem)));
            }
        }
    }
}