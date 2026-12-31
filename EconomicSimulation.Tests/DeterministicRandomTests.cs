using EconomicSimulation.Nucleus.State;
using Xunit;

namespace EconomicSimulation.Tests;

/// <summary>Юнит-тесты детерминированного PRNG (основа воспроизводимости симуляции).</summary>
public sealed class DeterministicRandomTests
{
    [Fact]
    public void SameSeed_ProducesSameSequence()
    {
        var a = new DeterministicRandom(42);
        var b = new DeterministicRandom(42);

        for (var i = 0; i < 100; i++)
            Assert.Equal(a.NextDouble(), b.NextDouble());
    }

    [Fact]
    public void DifferentSeeds_ProduceDifferentSequences()
    {
        var a = new DeterministicRandom(42);
        var b = new DeterministicRandom(43);

        // Практически гарантированно хотя бы одно значение совпадёт с другой последовательностью.
        var firstA = a.NextDouble();
        var firstB = b.NextDouble();
        Assert.NotEqual(firstA, firstB);
    }

    [Fact]
    public void State_RestoresSequence()
    {
        var a = new DeterministicRandom(42);
        for (var i = 0; i < 50; i++) a.NextDouble();
        var state = a.State;

        var b = new DeterministicRandom(1);
        b.State = state;

        for (var i = 0; i < 50; i++)
            Assert.Equal(a.NextDouble(), b.NextDouble());
    }

    [Fact]
    public void ZeroSeed_IsNormalizedToOne()
    {
        var rng = new DeterministicRandom(0);
        Assert.Equal(1UL, rng.State);

        var rng2 = new DeterministicRandom(7);
        rng2.State = 0;
        Assert.Equal(1UL, rng2.State);
    }

    [Fact]
    public void NextInt_StaysInRange()
    {
        var rng = new DeterministicRandom(7);
        for (var i = 0; i < 1000; i++)
        {
            var v = rng.NextInt(3, 9);
            Assert.InRange(v, 3, 8);
        }
    }

    [Fact]
    public void NextInt_InvalidRange_Throws()
    {
        var rng = new DeterministicRandom(7);
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(5, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(5, 1));
    }

    [Fact]
    public void Shuffle_IsDeterministic_AndPreservesElements()
    {
        var rng1 = new DeterministicRandom(42);
        var rng2 = new DeterministicRandom(42);
        var l1 = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8 };
        var l2 = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8 };

        rng1.Shuffle(l1);
        rng2.Shuffle(l2);

        Assert.Equal(l1, l2);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }, l1.OrderBy(x => x));
    }
}