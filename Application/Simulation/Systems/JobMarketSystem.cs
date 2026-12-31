using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Constants;

namespace EconomicSimulation.Application.Simulation.Systems;

/// <summary>
/// Рынок труда: увольнения по марже (с карьерной защитой новичков от увольнений),
/// найм безработных по reservation wage, переманивание работников между бизнесами
/// (с ограничением зарплаты потенциальным профитом работника, кулдауном и лимитом
/// шага ставки — торг не бесконечен), переходы employed → better offer,
/// авто-повышение зарплат для незаполненных вакансий.
/// </summary>
public sealed class JobMarketSystem : IWorldSystem
{
    public void Run(World world)
    {
        if (world.Debug.DisableJobMarket) return;
        FireUnprofitable(world);
        HireUnemployed(world);
        PoachWorkers(world);
        HandleSwitches(world);
        AdjustVacancies(world);
    }

    // ---------- Firing ----------

    private static void FireUnprofitable(World world)
    {
        foreach (var biz in world.Businesses)
        {
            // 1) Не может позволить зарплаты → сокращает (новичков под карьерной
            //    защитой не трогаем; если под защитой все — сокращать некого).
            while (true)
            {
                var wageJobs = biz.WorkerJobs.Where(j => j.WorkerId.HasValue).ToList();
                var fireable = wageJobs.Where(j => !IsTenureProtected(world, j)).ToList();
                if (fireable.Count == 0) break;

                var totalWages = wageJobs.Sum(j => j.Salary);
                if (biz.Cash >= totalWages) break;

                var worst = fireable.OrderBy(j => WorkerValue(world, biz, j)).First();
                FireWorker(world, biz, worst);
            }

            // 2) Работник не окупается → увольняем (кроме защищённых карьерной защитой)
            foreach (var job in biz.WorkerJobs.Where(j => j.WorkerId.HasValue).ToList())
            {
                if (IsTenureProtected(world, job)) continue;
                var value = WorkerValue(world, biz, job);
                if (value < job.Salary * (1 - JobMarketConstants.FireProfitMargin))
                    FireWorker(world, biz, job);
            }
        }
    }

    private static void FireWorker(World world, Business biz, Job job)
    {
        if (job.WorkerId is not int wid) return;
        var worker = world.GetResident(wid);
        job.WorkerId = null;
        job.VacantTicks = 0;

        if (worker is not null && worker.CurrentJobId == job.Id)
        {
            worker.CurrentJobId = null;
            worker.IsLookingForJob = true;
        }
    }

    /// <summary>Карьерная защита: работник, наймленный недавно, не увольняется
    /// (стабилизация занятости против текучки кадров; см. TenureProtectionTicks).
    /// Работники с HiredTick = null (legacy / никогда не трудоустроен) не защищены.</summary>
    private static bool IsTenureProtected(World world, Job job) =>
        job.WorkerId is int wid &&
        world.GetResident(wid) is Resident w &&
        w.HiredTick is int hired &&
        world.Tick - hired < JobMarketConstants.TenureProtectionTicks;

    // ---------- Hiring ----------

    private static void HireUnemployed(World world)
    {
        var vacancies = world.Businesses
            .SelectMany(b => b.Jobs)
            .Where(j => j.IsVacant && !j.IsOwnerJob)
            .OrderByDescending(j => j.Salary)
            .ToList();

        if (vacancies.Count == 0) return;

        var unemployed = world.Residents
            .Where(r => r.CurrentJobId is null && r.IsLookingForJob)
            .ToList();

        if (unemployed.Count == 0) return;

        foreach (var vacancy in vacancies)
        {
            if (vacancy.WorkerId.HasValue) continue;

            var biz = world.GetBusiness(vacancy.BusinessId);
            if (biz is null) continue;

            var candidate = unemployed
                .Where(c => c.ComputeReservationWage(world) <= vacancy.Salary)
                .Where(c => WorkerValueFor(world, biz, c) >= vacancy.Salary * (1 + JobMarketConstants.HireProfitMargin))
                .OrderByDescending(c => WorkerValueFor(world, biz, c))
                .FirstOrDefault();

            if (candidate is null) continue;

            vacancy.WorkerId = candidate.Id;
            vacancy.VacantTicks = 0;
            candidate.CurrentJobId = vacancy.Id;
            candidate.IsLookingForJob = false;
            candidate.HiredTick = world.Tick;   // отсчёт карьерной защиты
            unemployed.Remove(candidate);
        }
    }

    // ---------- Poaching ----------

    /// <summary>
    /// Бизнес переманивает «более лучшего» работника из другого бизнеса.
    /// Предложение ограничено двумя потолками:
    /// 1) зарплата не превышает потенциальный профит работника для бизнеса
    ///    (WorkerValueFor × (1 − HireProfitMargin));
    /// 2) шаг ставки ограничен относительно текущей зарплаты (PoachSalaryCapMultiplier),
    ///    плюс кулдаун после переманивания (PoachCooldownTicks) — торг не может
    ///    продолжаться бесконечно. Не более MaxPoachesPerBusinessPerTick за тик.
    /// </summary>
    private static void PoachWorkers(World world)
    {
        foreach (var biz in world.Businesses)
        {
            if (biz.DistressLevel > 0 || biz.Cash <= 0m) continue;   // нездоровый бизнес не переманивает

            var poachesLeft = JobMarketConstants.MaxPoachesPerBusinessPerTick;

            // Кандидаты: трудоустроенные, не owner-job, не из этого бизнеса, вне кулдауна.
            var candidates = world.Residents
                .Where(w => w.CurrentJobId is int)
                .Select(w => (Worker: w, Job: world.GetJob(w.CurrentJobId!.Value)))
                .Where(t => t.Job is not null && !t.Job.IsOwnerJob && t.Job.BusinessId != biz.Id)
                .Where(t => !InPoachCooldown(world, t.Worker))
                .OrderByDescending(t => WorkerValueFor(world, biz, t.Worker))
                .ToList();

            foreach (var t in candidates)
            {
                if (poachesLeft <= 0) break;

                var offer = ComputePoachOffer(world, biz, t.Worker, t.Job!.Salary);
                if (offer is null) continue;    // сделка невыгодна/непривлекательна

                var slot = FindPoachSlot(world, biz);
                if (slot is null) continue;     // нет места

                // Старый бизнес теряет работника: его вакансия освобождается.
                t.Job!.WorkerId = null;
                t.Job!.VacantTicks = 0;

                slot.WorkerId = t.Worker.Id;
                slot.Salary = Math.Max(slot.Salary, offer.Value);
                slot.VacantTicks = 0;
                t.Worker.CurrentJobId = slot.Id;
                t.Worker.IsLookingForJob = false;
                t.Worker.LastPoachedTick = world.Tick;
                t.Worker.HiredTick = world.Tick;   // переманивание = новый найм (карьерная защита)

                poachesLeft--;
            }
        }
    }

    private static bool InPoachCooldown(World world, Resident worker) =>
        worker.LastPoachedTick is int last && world.Tick - last < JobMarketConstants.PoachCooldownTicks;

    /// <summary>
    /// Предложение при переманивании = min(стоимость работника в бизнесе × (1 − маржа),
    /// текущая зарплата × потолок шага). Null, если предложение непривлекательно
    /// (ниже порога смены места) — сделки нет.
    /// </summary>
    private static decimal? ComputePoachOffer(World world, Business biz, Resident worker, decimal currentSalary)
    {
        var valueCap = WorkerValueFor(world, biz, worker) * (1 - JobMarketConstants.HireProfitMargin);
        var escalationCap = currentSalary * JobMarketConstants.PoachSalaryCapMultiplier;
        var offer = Math.Min(valueCap, escalationCap);

        return offer >= currentSalary * JobMarketConstants.JobSwitchSalaryThreshold ? offer : null;
    }

    /// <summary>
    /// Место для переманенного: первая вакансия бизнеса, иначе новая работа,
    /// если бизнес недозаполнен (filled &lt; min(TargetWorkerCount, максимум)).
    /// </summary>
    private static Job? FindPoachSlot(World world, Business biz)
    {
        var vacancy = biz.WorkerJobs.FirstOrDefault(j => j.IsVacant);
        if (vacancy is not null) return vacancy;

        var filled = biz.WorkerJobs.Count(j => j.WorkerId.HasValue);
        var capacity = Math.Min(biz.TargetWorkerCount, BusinessConstants.MaxWorkerCountPerBusiness);
        if (filled >= capacity) return null;

        var job = new Job
        {
            Id = world.NextJobId++,
            BusinessId = biz.Id,
            Salary = 0m,          // зарплату установит предложение
            IsOwnerJob = false
        };
        biz.Jobs.Add(job);
        return job;
    }

    // ---------- Switching ----------

    private static void HandleSwitches(World world)
    {
        foreach (var resident in world.Residents.Where(r => r.CurrentJobId.HasValue).ToList())
        {
            var currentJob = world.GetJob(resident.CurrentJobId!.Value);
            if (currentJob is null || currentJob.IsOwnerJob) continue;

            var better = world.Businesses
                .SelectMany(b => b.Jobs)
                .Where(j => j.IsVacant && !j.IsOwnerJob)
                .Where(j => j.Salary >= currentJob.Salary * JobMarketConstants.JobSwitchSalaryThreshold)
                .Where(j => resident.ComputeReservationWage(world) <= j.Salary)
                .OrderByDescending(j => j.Salary)
                .FirstOrDefault();

            if (better is null) continue;

            var newBiz = world.GetBusiness(better.BusinessId);
            if (newBiz is null) continue;

            if (WorkerValueFor(world, newBiz, resident) < better.Salary * (1 + JobMarketConstants.HireProfitMargin))
                continue;

            // Переходим
            currentJob.WorkerId = null;
            currentJob.VacantTicks = 0;
            better.WorkerId = resident.Id;
            better.VacantTicks = 0;
            resident.CurrentJobId = better.Id;
            resident.IsLookingForJob = false;
            resident.HiredTick = world.Tick;   // отсчёт карьерной защиты
        }
    }

    // ---------- Vacancy lifecycle ----------

    private static void AdjustVacancies(World world)
    {
        foreach (var biz in world.Businesses)
        {
            // Авто-расширение: прибыльный бизнес открывает вакансии до TargetWorkerCount
            if (biz.DistressLevel == 0 && biz.Cash > 0)
            {
                var workerJobsCount = biz.WorkerJobs.Count();
                while (workerJobsCount < Math.Min(biz.TargetWorkerCount, BusinessConstants.MaxWorkerCountPerBusiness)
                       && !biz.WorkerJobs.Any(j => j.IsVacant))
                {
                    var salary = Math.Max(
                        BusinessConstants.DefaultWorkerSalary,
                        world.Government.MinimumWage);

                    biz.Jobs.Add(new Job
                    {
                        Id = world.NextJobId++,
                        BusinessId = biz.Id,
                        WorkerId = null,
                        Salary = salary,
                        IsOwnerJob = false
                    });
                    workerJobsCount++;
                }
            }

            // Авто-повышение зарплаты для «зависших» вакансий
            foreach (var job in biz.WorkerJobs.Where(j => j.IsVacant))
            {
                job.VacantTicks++;
                if (job.VacantTicks >= JobMarketConstants.WageRaiseIntervalTicks)
                {
                    job.Salary *= (1 + JobMarketConstants.WageRaisePercent);
                    job.VacantTicks = 0;
                }
            }
        }
    }

    // ---------- Value helpers ----------

    private static decimal WorkerValue(World world, Business biz, Job job)
    {
        if (job.WorkerId is not int wid) return 0m;
        var worker = world.GetResident(wid);
        return worker is null ? 0m : WorkerValueFor(world, biz, worker);
    }

    private static decimal WorkerValueFor(World world, Business biz, Resident worker)
    {
        var resource = world.GetResource(biz.ProducesResourceId);
        var outputPerWorker = resource?.OutputPerWorker ?? BusinessConstants.DefaultBaseOutputPerWorker;
        var output = outputPerWorker * worker.WorkEfficiency * (1.0 - worker.DefectRate);
        return (decimal)output * biz.SellingPrice;
    }
}