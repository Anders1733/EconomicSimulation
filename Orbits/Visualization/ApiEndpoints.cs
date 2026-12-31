namespace EconomicSimulation.Orbits.Visualization;
using EconomicSimulation.Nucleus.Money;

public static class ApiEndpoints
{
    public static void Map(WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/state", (SimulationHost host) => Results.Ok(host.GetSnapshot()));
        api.MapGet("/history", (SimulationHost host) => Results.Ok(host.GetHistory()));

        api.MapPost("/tick", (SimulationHost host, TickRequest req) => Guard(() => Results.Ok(host.Tick(req.Count))));
        api.MapPost("/tax", (SimulationHost host, SetTaxRequest req) => Guard(() => Results.Ok(host.SetTax(req.Name, req.Rate))));
        api.MapPost("/treasury", (SimulationHost host, TreasuryRequest req) => Guard(() => Results.Ok(host.AdjustTreasury(req.Action, req.Amount))));
        api.MapPost("/gift", (SimulationHost host, GiftRequest req) => Guard(() => Results.Ok(host.GiftResident(req.ResidentId, req.Amount))));
        api.MapPost("/cartel", (SimulationHost host, CreateCartelRequest req) => Guard(() => Results.Ok(host.CreateCartel(req.Name, req.Multiplier))));
        api.MapPost("/cartel/join", (SimulationHost host, CartelJoinRequest req) => Guard(() => Results.Ok(host.JoinCartel(req.CartelId, req.BusinessId))));
        api.MapPost("/cartel/leave", (SimulationHost host, CartelLeaveRequest req) => Guard(() => Results.Ok(host.LeaveCartel(req.BusinessId))));
        api.MapPost("/world/rebuild", (SimulationHost host) => Guard(() => Results.Ok(host.Rebuild())));
        api.MapPost("/world/save", (SimulationHost host) => Guard(() => { host.Save(); return Results.Ok(new { saved = true }); }));
        api.MapPost("/world/load", (SimulationHost host) => Guard(() => Results.Ok(host.Load())));
        api.MapPost("/names/seed", (SimulationHost host) => Guard(() => { host.SeedNames(); return Results.Ok(new { seeded = true }); }));
        api.MapPost("/government", (SimulationHost host, UpdateGovernmentRequest req) => Guard(() => Results.Ok(host.UpdateGovernment(req))));
        api.MapPost("/price-control", (SimulationHost host, SetPriceControlRequest req) => Guard(() => Results.Ok(host.SetPriceControl(req))));

        api.MapGet("/ledger", (SimulationHost host,
            int? from, int? to, string[]? account, string[]? reason, int? limit) =>
            Guard(() => Results.Ok(host.QueryLedger(from, to, account, reason, limit ?? 1000))));
        api.MapGet("/ledger/summary", (SimulationHost host) => Guard(() => Results.Ok(host.GetLedgerSummary())));

        api.MapGet("/ledger/filters", () =>
        {
            var dto = new LedgerFiltersDto
            {
                Reasons = MoneyReason.All.ToList(),
                VirtualSources = new List<string> { AccountIds.Emission, AccountIds.Initial },
                VirtualSinks = new List<string> { AccountIds.Burned }
            };
            return Results.Ok(dto);
        });

        api.MapPost("/debug/flags", (SimulationHost host, UpdateDebugFlagsRequest req) => Guard(() => Results.Ok(host.UpdateDebugFlags(req))));
        api.MapPost("/debug/clear-ledger", (SimulationHost host) => Guard(() => Results.Ok(host.ClearLedger())));
        api.MapGet("/debug/warnings", (SimulationHost host) => Guard(() => Results.Ok(host.GetWarnings())));

        api.MapGet("/settings", (SimulationHost host) => Results.Ok(host.GetSettings()));

        api.MapPost("/settings/rebuild", (SimulationHost host, SimulationSettingsDto req) => Guard(() => Results.Ok(host.RebuildWithSettings(req))));

        api.MapGet("/resource-ledger", (SimulationHost host,
            int? from, int? to, int[]? businessId, string[]? resourceId, string[]? reason, int? limit) =>
            Guard(() => Results.Ok(host.QueryResourceLedger(from, to, businessId, resourceId, reason, limit ?? 1000))));

        api.MapGet("/resource-ledger/filters", () =>
        {
            var dto = new ResourceLedgerFiltersDto
            {
                Reasons = ResourceReason.All.ToList()
            };
            return Results.Ok(dto);
        });

        api.MapGet("/resource-ledger/summary", (SimulationHost host) => Guard(() => Results.Ok(host.GetResourceLedgerSummary())));

        api.MapPost("/debug/clear-resource-ledger", (SimulationHost host) => Guard(() => Results.Ok(host.ClearResourceLedger())));
    }

    /// <summary>
    /// Единая обёртка эндпоинтов: исключение превращается в 400 с сообщением вместо 500.
    /// </summary>
    private static IResult Guard(Func<IResult> action)
    {
        try { return action(); }
        catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
    }
}