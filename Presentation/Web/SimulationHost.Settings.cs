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
    public SimulationSettingsDto GetSettings()
    {
        lock (_lock)
        {
            return new SimulationSettingsDto
            {
                InitialResidents = _settings.InitialResidents,
                InitialBusinesses = _settings.InitialBusinesses,
                InitialResidentMoney = _settings.InitialResidentMoney,
                InitialTreasury = _settings.InitialTreasury
            };
        }
    }

    public WorldSnapshot RebuildWithSettings(SimulationSettingsDto dto)
    {
        lock (_lock)
        {
            _settings = new SimulationOptions
            {
                InitialResidents = Math.Clamp(dto.InitialResidents, 1, 10_000),
                InitialBusinesses = Math.Clamp(dto.InitialBusinesses, 0, 1_000),
                InitialResidentMoney = Math.Max(0m, dto.InitialResidentMoney),
                InitialTreasury = Math.Max(0m, dto.InitialTreasury)
            };
            SaveSettings();
            _world = BuildDefaultWorld();
            _history.Reset();
            _repo.ClearHistory();
            return BuildSnapshot(_world);
        }
    }

    private SimulationOptions LoadSettings()
    {
        try
        {
            using var conn = _repo.OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Value FROM Meta WHERE Key = 'SimulationSettings'";
            if (cmd.ExecuteScalar() is string json && !string.IsNullOrEmpty(json))
            {
                // Персистим только числовые параметры (DTO), совместимо со старым JSON.
                var dto = JsonSerializer.Deserialize<SimulationSettingsDto>(json);
                if (dto is not null)
                    return new SimulationOptions
                    {
                        InitialResidents = dto.InitialResidents,
                        InitialBusinesses = dto.InitialBusinesses,
                        InitialResidentMoney = dto.InitialResidentMoney,
                        InitialTreasury = dto.InitialTreasury
                    };
            }
        }
        catch { /* fallthrough to defaults */ }

        return new SimulationOptions
        {
            InitialResidents = SimulationDefaults.InitialResidents,
            InitialBusinesses = SimulationDefaults.InitialBusinesses,
            InitialResidentMoney = SimulationDefaults.InitialResidentMoney,
            InitialTreasury = SimulationDefaults.InitialTreasury
        };
    }

    private void SaveSettings()
    {
        try
        {
            using var conn = _repo.OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO Meta (Key, Value) VALUES ('SimulationSettings', $v)
                            ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value";
            cmd.Parameters.AddWithValue("$v", JsonSerializer.Serialize(new SimulationSettingsDto
            {
                InitialResidents = _settings.InitialResidents,
                InitialBusinesses = _settings.InitialBusinesses,
                InitialResidentMoney = _settings.InitialResidentMoney,
                InitialTreasury = _settings.InitialTreasury
            }));
            cmd.ExecuteNonQuery();
        }
        catch { /* settings не критичны для работы */ }
    }

}
