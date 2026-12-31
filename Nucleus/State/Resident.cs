using EconomicSimulation.Nucleus.Constants;

namespace EconomicSimulation.Nucleus.State;

public sealed class Resident
{
    public int Id { get; init; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    public Personality Personality { get; set; } = new();

    /// <summary>0..1. Внимательность — влияет на брак.</summary>
    public double Attentiveness { get; set; } = 0.5;

    /// <summary>0..1. Образованность — влияет на брак и эффективность.</summary>
    public double Education { get; set; } = 0.5;

    public decimal Money { get; set; }

    public bool IsLookingForJob { get; set; }

    public int? CurrentJobId { get; set; }
    /// <summary>Тик, на котором жителя в последний раз переманил бизнес (null — никогда).
    /// Кулдаун против бесконечного торга зарплатами.</summary>
    public int? LastPoachedTick { get; set; }
    /// <summary>Тик найма на текущее место работы (null — никогда не трудоустроен).
    /// Карьерная защита: в первые TenureProtectionTicks тиков после найма работник
    /// неуязвим для увольнений (стабилизация занятости).</summary>
    public int? HiredTick { get; set; }
    /// <summary>Тик последнего открытия жителем бизнеса (null — никогда).
    /// Антимонополия: кулдаун открытия следующего бизнеса.</summary>
    public int? LastOpenedBusinessTick { get; set; }
    /// <summary>Сколько детей уже породил житель (макс. 2).</summary>
    public int ChildrenCount { get; set; }

    /// <summary>Средний доход за тик (скользящее среднее).</summary>
    public decimal AverageIncome { get; set; }

    /// <summary>Доход за текущий тик (сбрасывается в конце тика).</summary>
    public decimal IncomeThisTick { get; set; }

    /// <summary>Заработанный доход (зарплата + дивиденды), накопленный с последней подати
    /// подоходного налога. Налог платится прогрессивно раз в
    /// TaxConstants.IncomeTaxSettlementPeriodTicks тиков (TaxSystem).</summary>
    public decimal IncomeSinceLastTax { get; set; }
    /// <summary>Бизнесы, которыми житель владеет.</summary>
    public List<int> OwnedBusinessIds { get; } = new();

    // ---- Производные показатели ----

    /// <summary>Доля брака при производстве (0..1). Больше — хуже.</summary>
    public double DefectRate =>
        Math.Clamp(
            ResidentConstants.DefectRateBase
                - ResidentConstants.DefectRateAttentivenessImpact * Attentiveness
                - ResidentConstants.DefectRateEducationImpact * Education,
            ResidentConstants.DefectRateMin,
            ResidentConstants.DefectRateMax);

    /// <summary>Множитель эффективности труда (0.5 .. 1.5).</summary>
    public double WorkEfficiency =>
        ResidentConstants.WorkEfficiencyBase
            + ResidentConstants.WorkEfficiencyAttentivenessImpact * Attentiveness
            + ResidentConstants.WorkEfficiencyEducationImpact * Education;

    public string FullName => $"{FirstName} {LastName}".Trim();

    /// <summary>
    /// Минимальная зарплата, за которую житель согласится работать.
    /// Складывается из: стоимость жизни (с налогом), характер (Stability ↑, Risk ↓), минимум.
    /// </summary>
    public decimal ComputeReservationWage(World world)
    {
        var food = world.Resources.FirstOrDefault(r => r.IsBasicConsumptionGood);
        var foodPrice = food is null ? 0m
            : world.Businesses
                .Where(b => b.ProducesResourceId == food.Id)
                .Select(b => b.SellingPrice)
                .DefaultIfEmpty(food.BasePrice)
                .Average();

        var taxRate = (decimal)world.Government.GetRate("ConsumptionTax");
        var livingCost = foodPrice
            * (decimal)EconomyConstants.ConsumptionPerResident
            * (1 + taxRate);

        var stability = Personality[Personality.TraitStability];
        var risk = Personality[Personality.TraitRisk];

        var reservation = livingCost
            * (decimal)(1.0 + stability * JobMarketConstants.ReservationStabilityWeight)
            * (decimal)(1.0 - risk * JobMarketConstants.ReservationRiskWeight);

        return Math.Max(reservation, world.Government.MinimumWage);
    }
}