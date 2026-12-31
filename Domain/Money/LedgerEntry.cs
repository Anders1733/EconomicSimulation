namespace EconomicSimulation.Domain.Money;

public sealed record LedgerEntry(
    int Tick,
    string From,
    string To,
    decimal Amount,
    string Reason,
    string SourceSystem);