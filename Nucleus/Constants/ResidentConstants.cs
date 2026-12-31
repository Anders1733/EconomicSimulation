namespace EconomicSimulation.Nucleus.Constants;

/// <summary>Параметры модели эффективности и брака жителя.</summary>
public static class ResidentConstants
{
    // Доля брака: база минус вклады внимательности и образованности.
    public const double DefectRateBase = 0.30;
    public const double DefectRateAttentivenessImpact = 0.22;
    public const double DefectRateEducationImpact = 0.05;
    public const double DefectRateMin = 0.01;
    public const double DefectRateMax = 0.50;

    // Множитель эффективности труда: база плюс вклады.
    public const double WorkEfficiencyBase = 0.50;
    public const double WorkEfficiencyAttentivenessImpact = 0.30;
    public const double WorkEfficiencyEducationImpact = 0.20;

    // Допустимые значения самих параметров жителя.
    public const double AttentivenessMin = 0.0;
    public const double AttentivenessMax = 1.0;
    public const double EducationMin = 0.0;
    public const double EducationMax = 1.0;
}