namespace EconomicSimulation.Nucleus.Money;

public sealed record ResourceLedgerEntry(
    int Tick,
    int BusinessId,
    string ResourceId,
    double Delta,
    string Reason,
    string SourceSystem);