using EconomicSimulation.Nucleus.Constants;

namespace EconomicSimulation.Nucleus.State;

/// <summary>
/// Характер жителя — расширяемый набор черт в диапазоне [-1, 1].
/// Новые черты можно добавлять без изменения кода: просто новое имя + значение.
/// </summary>
public sealed class Personality
{
    public const string TraitGreed = "Greed";         // жадность
    public const string TraitStability = "Stability";     // скромная стабильность
    public const string TraitRisk = "Risk";          // склонность к риску
    public const string TraitDiligence = "Diligence";     // прилежность
    public const string TraitAmbition = "Ambition";      // амбиции
    public const string TraitConservatism = "Conservatism";  // консерватизм

    private readonly Dictionary<string, double> _traits = new();

    public Personality() { }

    public Personality(IEnumerable<KeyValuePair<string, double>> source)
    {
        foreach (var kv in source)
            _traits[kv.Key] = Math.Clamp(kv.Value, PersonalityConstants.TraitMin, PersonalityConstants.TraitMax);
    }

    public double this[string trait]
    {
        get => _traits.GetValueOrDefault(trait, 0.0);
        set => _traits[trait] = Math.Clamp(value, PersonalityConstants.TraitMin, PersonalityConstants.TraitMax);
    }

    public IReadOnlyDictionary<string, double> Traits => _traits;

    public static Personality FromTraits(params (string Name, double Value)[] traits)
    {
        var p = new Personality();
        foreach (var (name, value) in traits)
            p[name] = value;
        return p;
    }

    public Personality Clone() => new(_traits);
}