using EconomicSimulation.Nucleus.Setup;
using System.Text.Json;

namespace EconomicSimulation.Orbits.Visualization;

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
            // Настройки лежат в Meta — чтение через порт ядра, без SQL в орбите.
            var json = _repo.GetMeta("SimulationSettings");
            if (!string.IsNullOrEmpty(json))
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
            _repo.UpsertMeta("SimulationSettings", JsonSerializer.Serialize(new SimulationSettingsDto
            {
                InitialResidents = _settings.InitialResidents,
                InitialBusinesses = _settings.InitialBusinesses,
                InitialResidentMoney = _settings.InitialResidentMoney,
                InitialTreasury = _settings.InitialTreasury
            }));
        }
        catch { /* settings не критичны для работы */ }
    }

}
