namespace EconomicSimulation.Nucleus.Money;

public static class MoneyReason
{
    public const string InitialMoney = "InitialMoney";
    public const string Wage = "Wage";
    public const string IncomeTax = "IncomeTax";
    public const string Consumption = "Consumption";
    public const string ConsumptionTax = "ConsumptionTax";
    public const string Opex = "Opex";
    public const string Utility = "Utility";
    public const string PropertyTax = "PropertyTax";
    public const string PerCapitaTax = "PerCapitaTax";
    public const string Dividend = "Dividend";
    public const string OwnerInjection = "OwnerInjection";
    public const string Subsidy = "Subsidy";
    public const string UnemploymentBenefit = "UnemploymentBenefit";
    public const string BusinessSubsidy = "BusinessSubsidy";
    public const string BusinessInvestment = "BusinessInvestment";
    public const string BankruptcyLiquidation = "BankruptcyLiquidation";
    public const string TreasuryAdd = "TreasuryAdd";
    public const string TreasuryTake = "TreasuryTake";
    public const string Gift = "Gift";
    public const string BusinessPurchase = "BusinessPurchase";
    public const string ChildExpense = "ChildExpense";
    public const string BusinessIncomeTax = "BusinessIncomeTax";
    public const string GovProcurement = "GovProcurement";
    public static readonly IReadOnlyList<string> All = new[]
    {
    InitialMoney, Wage, IncomeTax, Consumption, ConsumptionTax,
    Opex, Utility, PropertyTax, PerCapitaTax,
    Dividend, OwnerInjection,
    Subsidy, UnemploymentBenefit, BusinessSubsidy,
    BusinessInvestment, BankruptcyLiquidation,
    TreasuryAdd, TreasuryTake, Gift,
    BusinessPurchase, ChildExpense,
    BusinessIncomeTax, GovProcurement
};
}