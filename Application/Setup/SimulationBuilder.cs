using EconomicSimulation.Application.Simulation.Systems;
using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Constants;
using EconomicSimulation.Domain.Money;
using EconomicSimulation.Infrastructure.Names;

namespace EconomicSimulation.Application.Setup;

public sealed class SimulationBuilder
{
    private readonly NameGenerator _names;

    public SimulationBuilder(NameGenerator names) => _names = names;

    public World Build(Action<SimulationOptions> configure)
    {
        var options = new SimulationOptions();
        configure(options);

        var world = new World();
        if (options.InitialTreasury > 0m)
        {
            world.Transfer(AccountIds.Initial, AccountIds.Government,
                options.InitialTreasury, MoneyReason.InitialMoney, nameof(SimulationBuilder));
        }
        SeedResources(world);

        for (var i = 0; i < options.InitialResidents; i++)
            AddResident(world, options);

        for (var i = 0; i < options.InitialBusinesses; i++)
            AddBusiness(world, i);

        return world;
    }

    private void SeedResources(World world)
    {
        foreach (var r in DefaultResources.Create())
            world.Resources.Add(r);
    }

    private void AddResident(World world, SimulationOptions options)
    {
        var resident = new Resident
        {
            Id = world.NextResidentId++,
            FirstName = _names.Next("FirstName"),
            LastName = _names.Next("LastName"),
            Money = 0m,
            Attentiveness = world.Rng.NextDouble() * SimulationDefaults.AttentivenessRange
              + SimulationDefaults.AttentivenessMin,
            Education = world.Rng.NextDouble() * SimulationDefaults.EducationRange
              + SimulationDefaults.EducationMin,
            IsLookingForJob = true,
            Personality = options.DefaultPersonality.Clone()
        };

        // Случайный разброс характера.
        resident.Personality[Personality.TraitAmbition] +=
            world.Rng.NextDouble() * SimulationDefaults.PersonalityJitterRange
            + SimulationDefaults.PersonalityJitterOffset;
        resident.Personality[Personality.TraitRisk] +=
            world.Rng.NextDouble() * SimulationDefaults.PersonalityJitterRange
            + SimulationDefaults.PersonalityJitterOffset;

        world.Residents.Add(resident);
        world.Transfer(AccountIds.Initial, AccountIds.Resident(resident.Id),
            options.InitialResidentMoney, MoneyReason.InitialMoney, nameof(SimulationBuilder));
    }

    private void AddBusiness(World world, int index)
    {
        var owner = world.Residents.FirstOrDefault(r =>
            r.OwnedBusinessIds.Count == 0 && r.CurrentJobId is null);
        if (owner is null) return;

        var resources = world.Resources;
        if (resources.Count == 0) return;

        // Раскидываем стартовые бизнесы по разным ресурсам: 0 → food, 1 → wood, 2 → boards, ...
        var resource = resources[index % resources.Count];

        var biz = new Business
        {
            Id = world.NextBusinessId++,
            Name = $"{owner.LastName} {resource.Name} Co.",
            OwnerId = owner.Id,
            ProducesResourceId = resource.Id,
            SellingPrice = resource.BasePrice,
            CreatedTick = world.Tick
        };

        var ownerJob = new Job
        {
            Id = world.NextJobId++,
            BusinessId = biz.Id,
            WorkerId = owner.Id,
            Salary = 0m,
            IsOwnerJob = true
        };

        var workerJob = new Job
        {
            Id = world.NextJobId++,
            BusinessId = biz.Id,
            WorkerId = null,
            Salary = BusinessConstants.DefaultWorkerSalary,
            IsOwnerJob = false
        };

        biz.Jobs.Add(ownerJob);
        biz.Jobs.Add(workerJob);

        world.Businesses.Add(biz);
        biz.Quality = BusinessConstants.DefaultQuality
              * world.TechLevel
              * QualitySystem.ComputeFactor(world, biz);
        owner.OwnedBusinessIds.Add(biz.Id);
        owner.CurrentJobId = ownerJob.Id;
        owner.IsLookingForJob = false;
        world.Transfer(AccountIds.Resident(owner.Id), AccountIds.Business(biz.Id),
            world.Government.BusinessCreationCost,
            MoneyReason.BusinessInvestment, nameof(SimulationBuilder));
        world.Transfer(AccountIds.Resident(owner.Id), AccountIds.Business(biz.Id),
    BusinessConstants.InitialBusinessInvestment,
    MoneyReason.BusinessInvestment, nameof(SimulationBuilder));
    }
}

public sealed class SimulationOptions
{
    public int InitialResidents { get; set; } = SimulationDefaults.InitialResidents;
    public int InitialBusinesses { get; set; } = SimulationDefaults.InitialBusinesses;
    public decimal InitialResidentMoney { get; set; } = SimulationDefaults.InitialResidentMoney;
    public Personality DefaultPersonality { get; set; } = SimulationDefaults.CreateDefaultPersonality();
    public decimal InitialTreasury { get; set; } = SimulationDefaults.InitialTreasury;
}