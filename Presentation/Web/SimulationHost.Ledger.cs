using EconomicSimulation.Application.Setup;
using EconomicSimulation.Application.Simulation;
using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Money;
using EconomicSimulation.Infrastructure.Names;
using EconomicSimulation.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace EconomicSimulation.Presentation.Web;

public sealed partial class SimulationHost
{
    public ResourceLedgerQueryResult QueryResourceLedger(int? fromTick, int? toTick,
    int[]? businessIds, string[]? resourceIds, string[]? reasons, int limit = 1000)
    {
        lock (_lock)
        {
            var bizSet = businessIds is { Length: > 0 } ? new HashSet<int>(businessIds) : null;
            var resSet = resourceIds is { Length: > 0 } ? new HashSet<string>(resourceIds) : null;
            var reaSet = reasons is { Length: > 0 } ? new HashSet<string>(reasons) : null;

            var filtered = _world.ResourceLedger.Entries
                .Where(e => fromTick is null || e.Tick >= fromTick.Value)
                .Where(e => toTick is null || e.Tick <= toTick.Value)
                .Where(e => bizSet is null || bizSet.Contains(e.BusinessId))
                .Where(e => resSet is null || resSet.Contains(e.ResourceId))
                .Where(e => reaSet is null || reaSet.Contains(e.Reason))
                .ToList();

            var total = filtered.Count;
            var taken = filtered
                .TakeLast(Math.Max(1, limit))
                .Select(e => new ResourceLedgerEntryDto
                {
                    Tick = e.Tick,
                    BusinessId = e.BusinessId,
                    BusinessName = _world.GetBusiness(e.BusinessId)?.Name ?? $"#{e.BusinessId}",
                    ResourceId = e.ResourceId,
                    ResourceName = _world.GetResource(e.ResourceId)?.Name ?? e.ResourceId,
                    Delta = e.Delta,
                    Reason = e.Reason,
                    Source = e.SourceSystem
                })
                .ToList();

            return new ResourceLedgerQueryResult
            {
                Count = taken.Count,
                TotalMatching = total,
                Entries = taken
            };
        }
    }

    public ResourceLedgerSummaryDto GetResourceLedgerSummary()
    {
        lock (_lock)
        {
            var tick = _world.Tick;
            var tickEntries = _world.ResourceLedger.Entries.Where(e => e.Tick == tick).ToList();

            var byReason = tickEntries
                .GroupBy(e => e.Reason)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.Delta));

            return new ResourceLedgerSummaryDto
            {
                Tick = tick,
                TotalEntries = _world.ResourceLedger.Count,
                CurrentTickEntries = tickEntries.Count,
                CurrentTickByReason = byReason
            };
        }
    }

    public WorldSnapshot ClearResourceLedger()
    {
        lock (_lock)
        {
            _world.ResourceLedger.Clear();
            return BuildSnapshot(_world);
        }
    }

    public LedgerQueryResult QueryLedger(int? fromTick, int? toTick,
        string[]? accounts, string[]? reasons, int limit = 1000)
    {
        lock (_lock)
        {
            var accSet = accounts is { Length: > 0 } ? new HashSet<string>(accounts) : null;
            var reaSet = reasons is { Length: > 0 } ? new HashSet<string>(reasons) : null;

            var filtered = _world.Ledger.Entries
                .Where(e => fromTick is null || e.Tick >= fromTick.Value)
                .Where(e => toTick is null || e.Tick <= toTick.Value)
                .Where(e => accSet is null || accSet.Contains(e.From) || accSet.Contains(e.To))
                .Where(e => reaSet is null || reaSet.Contains(e.Reason))
                .ToList();

            var total = filtered.Count;
            var taken = filtered
                .TakeLast(Math.Max(1, limit))
                .Select(e => new LedgerEntryDto
                {
                    Tick = e.Tick,
                    From = e.From,
                    To = e.To,
                    Amount = e.Amount,
                    Reason = e.Reason,
                    Source = e.SourceSystem
                })
                .ToList();

            return new LedgerQueryResult
            {
                Count = taken.Count,
                TotalMatching = total,
                Entries = taken
            };
        }
    }

    public LedgerSummaryDto GetLedgerSummary()
    {
        lock (_lock)
        {
            var tick = _world.Tick;
            var tickEntries = _world.Ledger.Entries.Where(e => e.Tick == tick).ToList();

            var byReason = tickEntries
                .GroupBy(e => e.Reason)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

            return new LedgerSummaryDto
            {
                Tick = tick,
                TotalMoneySupply = _world.TotalMoneySupply,
                ExternalSector = _world.ExternalSector,
                Treasury = _world.Government.Treasury,
                LedgerEntriesTotal = _world.Ledger.Count,
                LedgerEntriesCurrentTick = tickEntries.Count,
                CurrentTickByReason = byReason
            };
        }
    }
    public WorldSnapshot ClearLedger()
    {
        lock (_lock)
        {
            _world.Ledger.Clear();
            return BuildSnapshot(_world);
        }
    }
}
