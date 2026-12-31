namespace EconomicSimulation.Nucleus.State;

public sealed class Cartel
{
    public int Id { get; init; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Общий множитель цены для участников.</summary>
    public decimal PriceMultiplier { get; set; } = 1.0m;

    public List<int> MemberBusinessIds { get; } = new();

    public void ApplyPricing(World world)
    {
        foreach (var bizId in MemberBusinessIds)
        {
            var biz = world.Businesses.FirstOrDefault(b => b.Id == bizId);
            if (biz is null) continue;

            var resource = world.Resources.FirstOrDefault(r => r.Id == biz.ProducesResourceId);
            if (resource is null) continue;

            biz.SellingPrice = resource.BasePrice * PriceMultiplier;
        }
    }
}