using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Constants;

namespace EconomicSimulation.Application.Simulation.Systems;

public sealed class QualitySystem : IWorldSystem
{
    public void Run(World world)
    {
        var techRate = world.Government.TechnologicalGrowthRate;
        if (techRate > 0.0)
            world.TechLevel *= 1.0 + techRate;

        foreach (var biz in world.Businesses)
        {
            var factor = ComputeFactor(world, biz);
            biz.Quality = BusinessConstants.DefaultQuality * world.TechLevel * factor;
        }
    }

    /// <summary>
    /// Множитель качества от состава работников.
    /// 1.0 — нейтрально (Education=0.5, DefectRate=0).
    /// </summary>
    public static double ComputeFactor(World world, Business biz)
    {
        var filled = biz.FilledJobs.ToList();
        if (filled.Count == 0) return 1.0;

        double sumEdu = 0, sumDefect = 0;
        int count = 0;

        foreach (var job in filled)
        {
            var w = world.GetResident(job.WorkerId!.Value);
            if (w is null) continue;
            sumEdu += w.Education;
            sumDefect += w.DefectRate;
            count++;
        }

        if (count == 0) return 1.0;

        var avgEdu = sumEdu / count;
        var avgDefect = sumDefect / count;

        return 1.0
               + (avgEdu - 0.5) * BusinessConstants.QualityEducationImpact
               - avgDefect * BusinessConstants.QualityDefectImpact;
    }
}