using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using EconomicSimulation.Nucleus.Money;

namespace EconomicSimulation.Nucleus.Engine.Systems;

public sealed class ConsumptionSystem : IWorldSystem
{
    public void Run(World world)
    {
        var basicResources = world.Resources.Where(r => r.IsBasicConsumptionGood).ToList();
        if (basicResources.Count == 0) return;

        var consumptionTax = world.Government.GetRate("ConsumptionTax");

        foreach (var resource in basicResources)
        {
            var period = Math.Max(1, resource.ConsumptionPeriodTicks);

            // Кто из жителей в этом тике покупает этот ресурс.
            var dueResidents = world.Residents
                .Where(r => (world.Tick + r.Id) % period == 0)
                .ToList();

            if (dueResidents.Count == 0) continue;

            var businesses = world.Businesses
                .Where(b => b.ProducesResourceId == resource.Id)
                .ToList();
            world.Rng.Shuffle(businesses);
            businesses = businesses
                .OrderBy(b => b.SellingPrice)
                .ThenByDescending(b => b.Quality)
                .ToList();

            if (businesses.Count == 0) continue;

            var totalSupply = businesses.Sum(b => b.Inventory.GetValueOrDefault(resource.Id));
            var totalDemand = dueResidents.Count * EconomyConstants.ConsumptionPerResident;
            if (totalSupply <= 0 || totalDemand <= 0) continue;

            var rationing = Math.Min(1.0, totalSupply / totalDemand);

            world.Rng.Shuffle(dueResidents);

            foreach (var resident in dueResidents)
            {
                var desired = EconomyConstants.ConsumptionPerResident * rationing;
                var resAccount = AccountIds.Resident(resident.Id);

                foreach (var biz in businesses)
                {
                    if (desired <= 0.0001) break;

                    var stock = biz.Inventory.GetValueOrDefault(resource.Id);
                    if (stock <= 0) continue;

                    var price = biz.SellingPrice;
                    var maxByStock = Math.Min(desired, stock);
                    double bought;

                    if (price <= 0m)
                    {
                        bought = maxByStock;
                    }
                    else
                    {
                        var costWithTax = (decimal)maxByStock * price * (1 + consumptionTax);
                        if (resident.Money >= costWithTax)
                        {
                            bought = maxByStock;
                        }
                        else
                        {
                            var affordableUnits = resident.Money / (price * (1 + consumptionTax));
                            bought = (double)Math.Clamp(affordableUnits, 0m, (decimal)maxByStock);
                        }
                    }

                    if (bought <= 0) continue;

                    var spent = (decimal)bought * price;
                    var tax = spent * consumptionTax;

                    world.Transfer(resAccount, AccountIds.Business(biz.Id),
                        spent, MoneyReason.Consumption, nameof(ConsumptionSystem));
                    if (tax > 0m)
                        world.Transfer(resAccount, AccountIds.Government,
                            tax, MoneyReason.ConsumptionTax, nameof(ConsumptionSystem));

                    biz.Inventory[resource.Id] = Math.Max(0, stock - bought);
                    desired -= bought;

                    world.ResourceLedger.Record(new ResourceLedgerEntry(
                        world.Tick, biz.Id, resource.Id, -bought,
                        ResourceReason.SaleToResident, nameof(ConsumptionSystem)));
                }
            }
        }
    }
}