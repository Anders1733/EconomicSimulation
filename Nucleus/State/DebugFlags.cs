namespace EconomicSimulation.Nucleus.State;

public sealed class DebugFlags
{
    public bool DisableBusinessDecisions { get; set; }
    public bool DisableBankruptcy { get; set; }
    public bool DisableJobMarket { get; set; }
    public bool DisableProduction { get; set; }
    public bool DisableConsumption { get; set; }

    public bool AnyActive =>
        DisableBusinessDecisions || DisableBankruptcy ||
        DisableJobMarket || DisableProduction || DisableConsumption;
}