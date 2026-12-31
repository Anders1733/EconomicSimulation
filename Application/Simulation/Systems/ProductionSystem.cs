using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Money;

namespace EconomicSimulation.Application.Simulation.Systems;

public sealed class ProductionSystem : IWorldSystem
{
    public void Run(World world)
    {
        if (world.Debug.DisableProduction) return;

        foreach (var biz in world.Businesses)
        {
            var resource = world.GetResource(biz.ProducesResourceId);
            if (resource is null) continue;

            var filledJobs = biz.FilledJobs.ToList();
            if (filledJobs.Count == 0) continue;

            double potentialOutput = 0;
            foreach (var job in filledJobs)
            {
                var worker = world.GetResident(job.WorkerId!.Value);
                if (worker is null) continue;
                potentialOutput += resource.OutputPerWorker
                                   * worker.WorkEfficiency
                                   * (1.0 - worker.DefectRate);
            }

            if (potentialOutput <= 0) continue;

            double scale = 1.0;
            foreach (var input in resource.Inputs)
            {
                var required = potentialOutput * input.AmountPerOutput;
                if (required <= 0) continue;
                var available = biz.Inventory.GetValueOrDefault(input.ResourceId);
                var inputScale = available / required;
                if (inputScale < scale) scale = inputScale;
            }

            // Добывающийся ресурс (без рецепта) черпается из мирового запаса 1:1.
            if (resource.Inputs.Count == 0)
            {
                var stockScale = resource.AvailableSupply >= potentialOutput
                    ? 1.0
                    : Math.Max(0.0, resource.AvailableSupply) / potentialOutput;
                if (stockScale < scale) scale = stockScale;
            }

            if (scale <= 0) continue;

            if (resource.Inputs.Count > 0)
            {
                foreach (var input in resource.Inputs)
                {
                    var consumed = potentialOutput * scale * input.AmountPerOutput;
                    if (consumed > 0)
                    {
                        world.ResourceLedger.Record(new ResourceLedgerEntry(
                            world.Tick, biz.Id, input.ResourceId, -consumed,
                            ResourceReason.Input, nameof(ProductionSystem)));
                    }
                    var current = biz.Inventory.GetValueOrDefault(input.ResourceId);
                    biz.Inventory[input.ResourceId] = Math.Max(0, current - consumed);
                }
            }

            var actualOutput = potentialOutput * scale;

            // Добыча истощает мировой запас (ресурсы без рецепта).
            if (resource.Inputs.Count == 0 && actualOutput > 0)
            {
                resource.AvailableSupply = Math.Max(0.0, resource.AvailableSupply - actualOutput);
                world.ResourceLedger.Record(new ResourceLedgerEntry(
                    world.Tick, biz.Id, resource.Id, -actualOutput,
                    ResourceReason.Extraction, nameof(ProductionSystem)));
            }

            if (actualOutput > 0)
            {
                world.ResourceLedger.Record(new ResourceLedgerEntry(
                    world.Tick, biz.Id, resource.Id, actualOutput,
                    ResourceReason.Production, nameof(ProductionSystem)));
            }
            biz.Inventory[resource.Id] = biz.Inventory.GetValueOrDefault(resource.Id) + actualOutput;
        }
    }
}