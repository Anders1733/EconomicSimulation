using EconomicSimulation.Presentation.Web;

SQLitePCL.Batteries_V2.Init();

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SimulationHost>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
ApiEndpoints.Map(app);

// Порт задаётся в appsettings.json ("Urls"), переопределяется --urls или ASPNETCORE_URLS.
Console.WriteLine($"UI: {builder.Configuration["Urls"] ?? "http://localhost:5000"}");
app.Run();