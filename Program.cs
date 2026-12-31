using EconomicSimulation.Orbits.Persistence;
using EconomicSimulation.Orbits.Visualization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

SQLitePCL.Batteries_V2.Init();

var builder = WebApplication.CreateBuilder(args);

// Композиционный корень (GOD): орбиты собираются и «подключаются» к ядру здесь.
// Ядро знает только о портах (Nucleus.Ports); реализации орбит — Orbits/*.
builder.Services.AddSingleton<SimulationHost>(sp =>
{
    var worldRepo = new SqliteWorldRepository("world.db");
    var slotRepo = new SqliteWorldRepository("world_slot.db");
    var names = new NameGenerator(worldRepo.ConnectionString);
    return new SimulationHost(worldRepo, slotRepo, names,
        sp.GetRequiredService<ILoggerFactory>());
});

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
ApiEndpoints.Map(app);

// Порт задаётся в appsettings.json ("Urls"), переопределяется --urls или ASPNETCORE_URLS.
Console.WriteLine($"UI: {builder.Configuration["Urls"] ?? "http://localhost:5000"}");
app.Run();