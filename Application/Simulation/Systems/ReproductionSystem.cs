using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Constants;
using EconomicSimulation.Domain.Money;
using EconomicSimulation.Infrastructure.Names;

namespace EconomicSimulation.Application.Simulation.Systems;

public sealed class ReproductionSystem : IWorldSystem
{
    private readonly NameGenerator? _names;

    public ReproductionSystem(NameGenerator? names = null) => _names = names;

    public void Run(World world)
    {
        // 1. Обновляем средний доход у всех.
        foreach (var r in world.Residents)
        {
            if (r.AverageIncome == 0m && r.IncomeThisTick > 0m)
                r.AverageIncome = r.IncomeThisTick;
            else
                r.AverageIncome = r.AverageIncome * (1m - DemographyConstants.AverageIncomeAlpha)
                                + r.IncomeThisTick * DemographyConstants.AverageIncomeAlpha;
        }

        // 2. Проверяем условие рождения.
        // Стабильность демографии: рождают только работающие родители — безработные
        // копят субсидии и не должны бесконечно плодить население. Рычаги государства:
        //   • MaxChildrenPerResident — максимум детей на жителя (0 — рождения выключены);
        //   • MaxResidents — граница населения (0 — без ограничения).
        var gov = world.Government;
        var multiplier = (decimal)gov.ChildCostIncomeMultiplier;
        var candidates = world.Residents
            .Where(r => r.CurrentJobId != null
                     && r.ChildrenCount < gov.MaxChildrenPerResident
                     && r.AverageIncome > 0m
                     && r.Money >= multiplier * r.AverageIncome)
            .ToList();

        foreach (var parent in candidates)
        {
            if (gov.MaxResidents > 0 && world.Residents.Count >= gov.MaxResidents)
                break;   // граница населения достигнута

            var threshold = multiplier * parent.AverageIncome;

            var transferred = world.Transfer(
                AccountIds.Resident(parent.Id),
                AccountIds.Government,
                threshold,
                MoneyReason.ChildExpense,
                nameof(ReproductionSystem));

            if (transferred <= 0m) continue;   // защита: не хватило денег

            parent.ChildrenCount++;
            SpawnChild(world, parent);
        }

        // 3. Сбрасываем доход за тик.
        foreach (var r in world.Residents)
            r.IncomeThisTick = 0m;
    }


    private void SpawnChild(World world, Resident parent)
    {
        var childId = world.NextResidentId++;

        var child = new Resident
        {
            Id = childId,
            FirstName = _names?.Next("FirstName") ?? $"Child{childId}",
            LastName = parent.LastName,
            Attentiveness = Math.Clamp(
                parent.Attentiveness + world.Rng.NextDouble(-0.1, 0.1), 0.0, 1.0),
            Education = Math.Clamp(
                parent.Education + world.Rng.NextDouble(-0.1, 0.1), 0.0, 1.0),
            Money = 0m,
            IsLookingForJob = true,
            CurrentJobId = null,
            AverageIncome = 0m,
            ChildrenCount = 0,
            Personality = MutatePersonality(parent.Personality, world.Rng)
        };

        world.Residents.Add(child);
    }

    private static Personality MutatePersonality(Personality source, DeterministicRandom rng)
    {
        var p = source.Clone();
        foreach (var trait in new[]
                 {
                     Personality.TraitAmbition,
                     Personality.TraitRisk,
                     Personality.TraitStability,
                     Personality.TraitDiligence,
                     Personality.TraitGreed,
                     Personality.TraitConservatism
                 })
        {
            p[trait] = p[trait] + rng.NextDouble(-0.15, 0.15);
        }
        return p;
    }
}