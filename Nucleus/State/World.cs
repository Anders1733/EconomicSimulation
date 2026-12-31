using EconomicSimulation.Nucleus.Money;

namespace EconomicSimulation.Nucleus.State;

public sealed class World
{
    public int Tick { get; set; }

    public IndexedCollection<ResourceDefinition, string> Resources { get; } = new(r => r.Id);
    public IndexedCollection<Resident, int> Residents { get; } = new(r => r.Id);
    public IndexedCollection<Business, int> Businesses { get; } = new(b => b.Id);
    public List<Cartel> Cartels { get; } = new();
    public Government Government { get; } = new();

    public int NextResidentId { get; set; } = 1;
    public int NextBusinessId { get; set; } = 1;
    public int NextJobId { get; set; } = 1;
    public int NextCartelId { get; set; } = 1;

    public DeterministicRandom Rng { get; set; } = new(42UL);
    public DebugFlags Debug { get; set; } = new();
    public decimal ExternalSector { get; set; }
    /// <summary>Глобальный технологический уровень (растёт на TechnologicalGrowthRate за тик).</summary>
    public double TechLevel { get; set; } = 1.0;
    public MoneyLedger Ledger { get; } = new();
    public ResourceLedger ResourceLedger { get; } = new();
    public decimal TotalMoneySupply =>
        Residents.Sum(r => r.Money)
        + Businesses.Sum(b => b.Cash)
        + Government.Treasury
        + ExternalSector;

    // --- Единая точка движения денег ---

    /// <summary>
    /// Списывает с from, начисляет на to, пишет запись в ledger.
    /// Возвращает фактически переведённую сумму (клампится по остатку from).
    /// </summary>
    public decimal Transfer(string from, string to, decimal amount, string reason, string source)
    {
        if (amount <= 0m || from == to) return 0m;

        var fromVirtual = AccountIds.IsVirtualSource(from);
        var toVirtual = AccountIds.IsVirtualSink(to);

        var actual = amount;

        if (!fromVirtual)
        {
            var fromBal = RequireBalance(from);
            if (fromBal <= 0m) return 0m;
            if (fromBal < amount) actual = fromBal;
            SetBalance(from, fromBal - actual);
        }

        if (!toVirtual)
        {
            var toBal = RequireBalance(to);
            SetBalance(to, toBal + actual);
            if (!toVirtual && actual > 0m && reason != MoneyReason.InitialMoney &&
                to.StartsWith("res:", StringComparison.Ordinal) &&
                int.TryParse(to.AsSpan(4), out var rid))
            {
                var r = GetResident(rid);
                if (r is not null) r.IncomeThisTick += actual;
            }
        }

        Ledger.Record(new LedgerEntry(Tick, from, to, actual, reason, source));
        return actual;
    }

    private decimal RequireBalance(string account)
    {
        if (TryResolveBalance(account, out var bal)) return bal;
        throw new InvalidOperationException($"Unknown account: '{account}'");
    }

    private bool TryResolveBalance(string account, out decimal balance)
    {
        switch (account)
        {
            case AccountIds.Government: balance = Government.Treasury; return true;
            case AccountIds.External: balance = ExternalSector; return true;
            case AccountIds.Emission:
            case AccountIds.Burned:
            case AccountIds.Initial: balance = 0m; return true;
        }

        if (account.StartsWith("res:", StringComparison.Ordinal) &&
            int.TryParse(account.AsSpan(4), out var rid))
        {
            var r = GetResident(rid);
            if (r is null) { balance = 0m; return false; }
            balance = r.Money;
            return true;
        }

        if (account.StartsWith("biz:", StringComparison.Ordinal) &&
            int.TryParse(account.AsSpan(4), out var bid))
        {
            var b = GetBusiness(bid);
            if (b is null) { balance = 0m; return false; }
            balance = b.Cash;
            return true;
        }

        balance = 0m;
        return false;
    }

    private void SetBalance(string account, decimal value)
    {
        switch (account)
        {
            case AccountIds.Government: Government.Treasury = value; return;
            case AccountIds.External: ExternalSector = value; return;
            case AccountIds.Emission:
            case AccountIds.Burned:
            case AccountIds.Initial: return;
        }

        if (account.StartsWith("res:", StringComparison.Ordinal) &&
            int.TryParse(account.AsSpan(4), out var rid))
        {
            var r = GetResident(rid)
                ?? throw new InvalidOperationException($"Unknown resident: {rid}");
            r.Money = value;
            return;
        }

        if (account.StartsWith("biz:", StringComparison.Ordinal) &&
            int.TryParse(account.AsSpan(4), out var bid))
        {
            var b = GetBusiness(bid)
                ?? throw new InvalidOperationException($"Unknown business: {bid}");
            b.Cash = value;
            return;
        }

        throw new InvalidOperationException($"Unknown account: '{account}'");
    }

    // --- Существующие helper'ы ---

    public Resident? GetResident(int id) => Residents.TryGet(id, out var r) ? r : null;
    public Business? GetBusiness(int id) => Businesses.TryGet(id, out var b) ? b : null;
    public ResourceDefinition? GetResource(string id) => Resources.TryGet(id, out var r) ? r : null;

    /// <summary>
    /// Поиск работы по id. Пока линейный (работа хранится вложенно в Business.Jobs,
    /// глобальный индекс не поддерживается) — кандидат на оптимизацию отдельно.
    /// </summary>
    public Job? GetJob(int id) => Businesses.SelectMany(b => b.Jobs).FirstOrDefault(j => j.Id == id);
}