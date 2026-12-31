using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Money;

namespace EconomicSimulation.Application.Simulation.Systems;

public sealed class BusinessInputSystem : IWorldSystem
{
    public void Run(World world)
    {
        foreach (var biz in world.Businesses)
        {
            var resource = world.GetResource(biz.ProducesResourceId);
            if (resource is null || resource.Inputs.Count == 0) continue;

            var workers = biz.FilledJobs.Count();
            if (workers == 0) continue;

            foreach (var input in resource.Inputs)
            {
                var desired = resource.OutputPerWorker * input.AmountPerOutput * workers * 2.0;
                var current = biz.Inventory.GetValueOrDefault(input.ResourceId);
                var deficit = desired - current;
                if (deficit <= 0) continue;

                BuyFromSellers(world, biz, input.ResourceId, deficit);
            }
        }
    }

    private static void BuyFromSellers(World world, Business buyer, string inputId, double needed)
    {
        var sellers = world.Businesses
            .Where(b => b.Id != buyer.Id && b.ProducesResourceId == inputId)
            .Where(b => b.Inventory.GetValueOrDefault(inputId) > 0)
            .OrderBy(b => b.SellingPrice)
            .ToList();

        foreach (var seller in sellers)
        {
            if (needed <= 0) break;

            var stock = seller.Inventory[inputId];
            var price = seller.SellingPrice;
            if (price <= 0m) continue;

            var maxBuy = Math.Min(needed, stock);
            var cost = (decimal)maxBuy * price;

            if (buyer.Cash < cost)
            {
                var affordable = buyer.Cash / price;
                maxBuy = (double)Math.Clamp(affordable, 0m, (decimal)maxBuy);
            }
            if (maxBuy <= 0) continue;

            var actualCost = (decimal)maxBuy * price;
            world.Transfer(AccountIds.Business(buyer.Id), AccountIds.Business(seller.Id),
                actualCost, MoneyReason.BusinessPurchase, nameof(BusinessInputSystem));

            world.ResourceLedger.Record(new ResourceLedgerEntry(
                world.Tick, seller.Id, inputId, -maxBuy,
                ResourceReason.SaleToBusiness, nameof(BusinessInputSystem)));
            world.ResourceLedger.Record(new ResourceLedgerEntry(
                world.Tick, buyer.Id, inputId, maxBuy,
                ResourceReason.PurchaseFromBusiness, nameof(BusinessInputSystem)));

            seller.Inventory[inputId] = Math.Max(0, stock - maxBuy);
            buyer.Inventory[inputId] = buyer.Inventory.GetValueOrDefault(inputId) + maxBuy;
            needed -= maxBuy;
        }
    }
}