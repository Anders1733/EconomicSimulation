using EconomicSimulation.Nucleus.State;

namespace EconomicSimulation.Nucleus.Setup;

/// <summary>Дефолтные параметры новой симуляции.</summary>
public static class SimulationDefaults
{
    public const decimal InitialTreasury = 1000m;
    public const int InitialResidents = 20;
    public const int InitialBusinesses = 3;
    public const decimal InitialResidentMoney = 50m;

    // Генерация параметров жителя при старте (значение = min + random * range).
    public const double AttentivenessMin = 0.4;
    public const double AttentivenessRange = 0.6;
    public const double EducationMin = 0.3;
    public const double EducationRange = 0.7;

    // Разброс характера при старте: значение += random * range + offset.
    public const double PersonalityJitterRange = 0.6;
    public const double PersonalityJitterOffset = -0.3;

    // Дефолтный характер.
    public const double DefaultGreed = 0.2;
    public const double DefaultStability = 0.3;
    public const double DefaultDiligence = 0.4;
    public const double DefaultAmbition = 0.2;

    /// <summary>Свежий экземпляр дефолтного характера (каждый раз новый, чтобы не шарить ссылку).</summary>
    public static Personality CreateDefaultPersonality() => Personality.FromTraits(
        (Personality.TraitGreed, DefaultGreed),
        (Personality.TraitStability, DefaultStability),
        (Personality.TraitDiligence, DefaultDiligence),
        (Personality.TraitAmbition, DefaultAmbition));
}