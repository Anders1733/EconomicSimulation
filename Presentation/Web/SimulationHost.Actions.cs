using EconomicSimulation.Application.Setup;
using EconomicSimulation.Application.Simulation;
using EconomicSimulation.Domain;
using EconomicSimulation.Domain.Money;
using EconomicSimulation.Infrastructure.Names;
using EconomicSimulation.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace EconomicSimulation.Presentation.Web;

public sealed partial class SimulationHost
{
    public WorldSnapshot UpdateGovernment(UpdateGovernmentRequest req)
    {
        lock (_lock)
        {
            var g = _world.Government;
            if (req.UtilityFeePerBusiness is decimal ufb) g.UtilityFeePerBusiness = Math.Max(0, ufb);
            if (req.UtilityFeePerResident is decimal ufr) g.UtilityFeePerResident = Math.Max(0, ufr);
            if (req.PropertyTaxPerBusiness is decimal ptb) g.PropertyTaxPerBusiness = Math.Max(0, ptb);
            if (req.PerCapitaTaxPerResident is decimal pcr) g.PerCapitaTaxPerResident = Math.Max(0, pcr);
            if (req.ResidentSubsidyPerTick is decimal rst) g.ResidentSubsidyPerTick = Math.Max(0, rst);
            if (req.BusinessSubsidyPerTick is decimal bst) g.BusinessSubsidyPerTick = Math.Max(0, bst);
            if (req.UnemploymentBenefit is decimal ub) g.UnemploymentBenefit = Math.Max(0, ub);
            if (req.MinimumWage is decimal mw) g.MinimumWage = Math.Max(0, mw);
            if (req.OperatingCostMultiplier is decimal ocm) g.OperatingCostMultiplier = Math.Max(0, ocm);
            if (req.TechnologicalGrowthRate is double tgr) g.TechnologicalGrowthRate = Math.Max(0, tgr);
            if (req.BusinessCreationCost is decimal bcc) g.BusinessCreationCost = Math.Max(0, bcc);
            if (req.ChildCostIncomeMultiplier is double ccm) g.ChildCostIncomeMultiplier = Math.Max(0, ccm);
            if (req.GovContractIntervalTicks is int gci) g.GovContractIntervalTicks = Math.Max(0, gci);
            if (req.GovContractBudgetPerSector is decimal gcb) g.GovContractBudgetPerSector = Math.Max(0m, gcb);
            if (req.MaxChildrenPerResident is int mcp) g.MaxChildrenPerResident = Math.Max(0, mcp);
            if (req.MaxResidents is int mr) g.MaxResidents = Math.Max(0, mr);
            if (req.IncomeTaxFreeMinimum is decimal itfm) g.IncomeTaxFreeMinimum = Math.Max(0m, itfm);
            if (req.IncomeTaxBracket10UpTo is decimal it10) g.IncomeTaxBracket10UpTo = Math.Max(0m, it10);
            if (req.IncomeTaxBracket15UpTo is decimal it15) g.IncomeTaxBracket15UpTo = Math.Max(0m, it15);
            _repo.Save(_world);
            return BuildSnapshot(_world);
        }
    }

    public WorldSnapshot SetPriceControl(SetPriceControlRequest req)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(req.ResourceId))
                throw new InvalidOperationException("Пустой resourceId");

            var g = _world.Government;

            if (req.Floor is null) g.ResourcePriceFloor.Remove(req.ResourceId);
            else g.ResourcePriceFloor[req.ResourceId] = Math.Max(0.01m, req.Floor.Value);

            if (req.Ceiling is null) g.ResourcePriceCeiling.Remove(req.ResourceId);
            else g.ResourcePriceCeiling[req.ResourceId] = Math.Max(0.01m, req.Ceiling.Value);

            _repo.Save(_world);
            return BuildSnapshot(_world);
        }
    }

    public WorldSnapshot SetTax(string name, double rate)
    {
        lock (_lock)
        {
            if (!Government.KnownTaxNames.Contains(name))
                throw new InvalidOperationException(
                    $"Неизвестный налог: '{name}'. Известные: {string.Join(", ", Government.KnownTaxNames)}");

            _world.Government.TaxRates[name] = Math.Clamp(rate, 0.0, 1.0);
            _repo.Save(_world);
            return BuildSnapshot(_world);
        }
    }

    public WorldSnapshot AdjustTreasury(string action, decimal amount)
    {
        lock (_lock)
        {
            amount = Math.Max(0, amount);
            if (action == "add")
                _world.Transfer(AccountIds.Emission, AccountIds.Government,
                    amount, MoneyReason.TreasuryAdd, "Government");
            else if (action == "take")
                _world.Transfer(AccountIds.Government, AccountIds.Burned,
                    amount, MoneyReason.TreasuryTake, "Government");
            else throw new InvalidOperationException($"Неизвестное действие: {action}");

            _repo.Save(_world);
            return BuildSnapshot(_world);
        }
    }

    public WorldSnapshot GiftResident(int residentId, decimal amount)
    {
        lock (_lock)
        {
            var r = _world.GetResident(residentId)
                ?? throw new InvalidOperationException($"Житель #{residentId} не найден");
            _world.Transfer(AccountIds.Emission, AccountIds.Resident(residentId),
                Math.Max(0, amount), MoneyReason.Gift, "Government");
            _repo.Save(_world);
            return BuildSnapshot(_world);
        }
    }

    public WorldSnapshot CreateCartel(string name, decimal multiplier)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException("Пустое имя картеля");
            var c = new Cartel
            {
                Id = _world.NextCartelId++,
                Name = name,
                PriceMultiplier = multiplier
            };
            _world.Cartels.Add(c);
            _repo.Save(_world);
            return BuildSnapshot(_world);
        }
    }

    public WorldSnapshot JoinCartel(int cartelId, int businessId)
    {
        lock (_lock)
        {
            var c = _world.Cartels.FirstOrDefault(x => x.Id == cartelId)
                ?? throw new InvalidOperationException($"Картель #{cartelId} не найден");
            var b = _world.GetBusiness(businessId)
                ?? throw new InvalidOperationException($"Бизнес #{businessId} не найден");

            if (b.CartelId is int oldId)
            {
                var old = _world.Cartels.FirstOrDefault(x => x.Id == oldId);
                old?.MemberBusinessIds.Remove(b.Id);
            }
            if (!c.MemberBusinessIds.Contains(b.Id))
                c.MemberBusinessIds.Add(b.Id);
            b.CartelId = c.Id;
            c.ApplyPricing(_world);

            _repo.Save(_world);
            return BuildSnapshot(_world);
        }
    }

    public WorldSnapshot LeaveCartel(int businessId)
    {
        lock (_lock)
        {
            var b = _world.GetBusiness(businessId);
            if (b?.CartelId is int cid)
            {
                var c = _world.Cartels.FirstOrDefault(x => x.Id == cid);
                c?.MemberBusinessIds.Remove(b.Id);
                b.CartelId = null;
            }
            _repo.Save(_world);
            return BuildSnapshot(_world);
        }
    }

    public WorldSnapshot Rebuild()
    {
        lock (_lock)
        {
            _world = BuildDefaultWorld();
            _history.Reset();
            _repo.ClearHistory();
            return BuildSnapshot(_world);
        }
    }

    public void Save()
    {
        lock (_lock)
        {
            _slotRepo.Save(_world);
            _repo.Save(_world);
        }
    }

    public WorldSnapshot Load()
    {
        lock (_lock)
        {
            var loaded = _slotRepo.Load()
                ?? throw new InvalidOperationException("Сохранений нет. Сначала нажмите «Сохранить».");

            _world = loaded;
            _history.Reset();
            _repo.ClearHistory();
            _repo.Save(_world);
            return BuildSnapshot(_world);
        }
    }

    public void SeedNames()
    {
        lock (_lock)
        {
            using var conn = _repo.OpenConnection();
            using var tx = conn.BeginTransaction();

            InsertNames(conn, tx, "FirstName",
                "Иван", "Пётр", "Евгений", "Николай", "Олег", "Андрей", "Дмитрий",
                "Муххамед", "Сергей", "Мастурбек", "Алексей", "Геннадий", "Владимир",
                "Никита", "Михаил", "Ашот", "Сильвестр");
            InsertNames(conn, tx, "LastName",
                "Иванов", "Петров", "Сидоров", "Хуесосов", "Смирнов", "Пидоров",
                "Морозов", "Новиков", "Фёдоров", "Ебланов", "Попов", "Лебедев", "Блядов", "Пенисный", "Писик");

            tx.Commit();
        }
    }

    public WorldSnapshot UpdateDebugFlags(UpdateDebugFlagsRequest req)
    {
        lock (_lock)
        {
            var d = _world.Debug;
            if (req.DisableBusinessDecisions is bool v1) d.DisableBusinessDecisions = v1;
            if (req.DisableBankruptcy is bool v2) d.DisableBankruptcy = v2;
            if (req.DisableJobMarket is bool v3) d.DisableJobMarket = v3;
            if (req.DisableProduction is bool v4) d.DisableProduction = v4;
            if (req.DisableConsumption is bool v5) d.DisableConsumption = v5;
            _repo.Save(_world);
            return BuildSnapshot(_world);
        }
    }

}
