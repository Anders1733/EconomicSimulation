using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Money;

namespace EconomicSimulation.Application.Simulation.Systems;

public sealed class WageSystem : IWorldSystem
{
    public void Run(World world)
    {
        foreach (var biz in world.Businesses)
        {
            var wageJobs = biz.WorkerJobs.Where(j => j.WorkerId.HasValue).ToList();
            if (wageJobs.Count == 0) continue;

            var totalWages = wageJobs.Sum(j => j.Salary);
            var ratio = totalWages <= 0m ? 1m : Math.Min(1m, biz.Cash / totalWages);
            var bizAccount = AccountIds.Business(biz.Id);

            foreach (var job in wageJobs)
            {
                var worker = world.GetResident(job.WorkerId!.Value);
                if (worker is null) continue;

                var paidSalary = job.Salary * ratio;
                if (paidSalary <= 0m) continue;

                // Зарплата платится валом: подоходный налог удерживается ежемесячно
                // в TaxSystem (прогрессивная шкала по доходу, накопленному за «месяц»).
                world.Transfer(bizAccount, AccountIds.Resident(worker.Id),
                    paidSalary, MoneyReason.Wage, nameof(WageSystem));
                worker.IncomeSinceLastTax += paidSalary;
            }

            if (ratio < 1m) biz.WageShortfall = true;
        }
    }
}