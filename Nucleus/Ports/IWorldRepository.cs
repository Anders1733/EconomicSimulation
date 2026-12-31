using EconomicSimulation.Nucleus.Observation;
using EconomicSimulation.Nucleus.State;

namespace EconomicSimulation.Nucleus.Ports;

/// <summary>
/// Порт «ядра» (GOD): контракт внешнего хранилища состояния мира.
/// Ядро объявляет, что нужно уметь; орбита персистентности (Orbits/Persistence)
/// реализует контракт. Направление зависимости — к ядру.
/// </summary>
public interface IWorldRepository
{
    void Save(World world);
    World? Load();

    // ---------- Наблюдаемость: аналитическая история ----------

    /// <summary>Инкрементальное сохранение точек истории аналитики.</summary>
    void PersistHistory(IEnumerable<HistoryPoint> points, int currentTick, int capacity);

    /// <summary>Последние не более capacity точек, по возрастанию Tick.</summary>
    List<HistoryPoint> LoadHistory(int capacity);

    /// <summary>Полная очистка истории (Rebuild/Load — новый мир).</summary>
    void ClearHistory();

    // ---------- Служебные метаданные (Meta Key/Value) ----------

    /// <summary>Чтение значения из Meta (например, настройки симуляции).</summary>
    string? GetMeta(string key);

    /// <summary>Запись значения в Meta (идемпотентный upsert).</summary>
    void UpsertMeta(string key, string value);

    // ---------- Справочник имён ----------

    /// <summary>Сеет стартовый справочник имён (NameLookup) — данные и SQL
    /// живут в орбите персистентности; ядро лишь инициирует.</summary>
    void SeedNames();
}