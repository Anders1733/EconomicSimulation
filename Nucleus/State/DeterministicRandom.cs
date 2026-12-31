namespace EconomicSimulation.Nucleus.State;

/// <summary>
/// Детерминированный PRNG с сериализуемым состоянием (xorshift64*).
/// Нужен, чтобы save/load не «сдвигал» симуляцию: состояние — одно ulong.
/// </summary>
public sealed class DeterministicRandom
{
    private ulong _state;

    public DeterministicRandom(ulong seed) => _state = seed == 0 ? 1UL : seed;

    public ulong State
    {
        get => _state;
        set => _state = value == 0 ? 1UL : value;
    }

    public double NextDouble()
    {
        _state ^= _state >> 12;
        _state ^= _state << 25;
        _state ^= _state >> 27;
        return ((_state * 2685821657736338717UL) >> 11) * (1.0 / (1UL << 53));
    }

    public double NextDouble(double min, double max) => min + NextDouble() * (max - min);

    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
            throw new ArgumentOutOfRangeException(nameof(maxExclusive));
        return minInclusive + (int)(NextDouble() * (maxExclusive - minInclusive));
    }

    /// <summary>Перемешивает список алгоритмом Фишера — Йетса (детерминированно).</summary>
    public void Shuffle<T>(IList<T> list)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = NextInt(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}