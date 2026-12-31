namespace EconomicSimulation.Nucleus.Money;

public static class ResourceReason
{
    public const string Production = "Production";
    public const string Input = "Input";
    public const string SaleToResident = "SaleToResident";
    public const string SaleToBusiness = "SaleToBusiness";
    public const string PurchaseFromBusiness = "PurchaseFromBusiness";
    /// <summary>Добыча из мирового запаса (ресурсы без рецепта: еда, древесина, железо).</summary>
    public const string Extraction = "Extraction";
    /// <summary>Продажа складов государству по госзаказу (GovContractsSystem).</summary>
    public const string SaleToGovernment = "SaleToGovernment";

    public static readonly IReadOnlyList<string> All = new[]
    {
        Production, Input, SaleToResident, SaleToBusiness, PurchaseFromBusiness, Extraction, SaleToGovernment
    };
}