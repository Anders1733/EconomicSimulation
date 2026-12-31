namespace EconomicSimulation.Nucleus.Constants;

public static class BankruptcyConstants
{
    /// <summary>Сколько тиков подряд допустим дефицит, прежде чем бизнес принудительно закрывается.</summary>
    public const int GraceTicks = 3;

    /// <summary>При каком уровне дистресса владелец добровольно закрывает бизнес (меньше GraceTicks).</summary>
    public const int VoluntaryCloseDistressLevel = 2;
}