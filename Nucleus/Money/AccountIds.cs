namespace EconomicSimulation.Nucleus.Money;

public static class AccountIds
{
    public const string Government = "gov";
    public const string External = "ext";
    public const string Emission = "emission";   // виртуальный источник (эмиссия)
    public const string Burned = "burned";     // виртуальный сток (сжигание)
    public const string Initial = "initial";    // виртуальный источник (старт мира)

    public static string Resident(int id) => $"res:{id}";
    public static string Business(int id) => $"biz:{id}";

    public static bool IsVirtualSource(string account) =>
        account == Emission || account == Initial;

    public static bool IsVirtualSink(string account) =>
        account == Burned;
}