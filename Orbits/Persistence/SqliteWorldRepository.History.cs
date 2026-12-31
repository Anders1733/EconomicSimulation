using EconomicSimulation.Nucleus.Engine;
using EconomicSimulation.Nucleus.Observation;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace EconomicSimulation.Orbits.Persistence;

public sealed partial class SqliteWorldRepository
{
    // ---------- AnalyticsHistory persistence ----------

    private const string HistoryPersistedTickMeta = "HistoryPersistedTick";

    /// <summary>
    /// Инкрементальное сохранение истории аналитики (вызывается после Save каждый тик):
    /// дописываются точки с Tick &gt; HistoryPersistedTick; точки старше окна capacity
    /// удаляются, чтобы таблица была ограничена. Счётчик — в Meta.
    /// </summary>
    public void PersistHistory(IEnumerable<HistoryPoint> points, int currentTick, int capacity)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();

        var persistedRaw = GetMeta(conn, HistoryPersistedTickMeta);
        if (!int.TryParse(persistedRaw, out var persistedTick)) persistedTick = 0;

        var maxTick = persistedTick;
        foreach (var p in points)
        {
            if (p.Tick <= persistedTick) continue;
            InsertHistoryPoint(conn, tx, p);
            if (p.Tick > maxTick) maxTick = p.Tick;
        }

        // Окно: храним последние capacity тиков (как кольцевой буфер) — таблица ограничена.
        using var delCmd = conn.CreateCommand();
        delCmd.Transaction = tx;
        delCmd.CommandText = "DELETE FROM AnalyticsHistory WHERE Tick < $cutoff";
        delCmd.Parameters.AddWithValue("$cutoff", currentTick - capacity + 1);
        delCmd.ExecuteNonQuery();

        UpsertMeta(conn, tx, HistoryPersistedTickMeta, maxTick.ToString());
        tx.Commit();
    }

    private static void InsertHistoryPoint(SqliteConnection c, SqliteTransaction tx, HistoryPoint p)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"INSERT INTO AnalyticsHistory
            (Tick, MoneySupply, UnemploymentRate, Gini, PriceLevel, PricesJson, BusinessCashJson)
            VALUES ($tick, $ms, $ur, $gini, $pl, $prices, $cash)";
        cmd.Parameters.AddWithValue("$tick", p.Tick);
        cmd.Parameters.AddWithValue("$ms", (double)p.MoneySupply);
        cmd.Parameters.AddWithValue("$ur", p.UnemploymentRate);
        cmd.Parameters.AddWithValue("$gini", p.Gini);
        cmd.Parameters.AddWithValue("$pl", p.PriceLevel);
        cmd.Parameters.AddWithValue("$prices", JsonSerializer.Serialize(p.Prices));
        cmd.Parameters.AddWithValue("$cash", JsonSerializer.Serialize(p.BusinessCash));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Последние не более capacity точек истории, по возрастанию Tick.</summary>
    public List<HistoryPoint> LoadHistory(int capacity)
    {
        var result = new List<HistoryPoint>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT Tick, MoneySupply, UnemploymentRate, Gini, PriceLevel,
                                   PricesJson, BusinessCashJson
                            FROM AnalyticsHistory ORDER BY Tick";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var prices = JsonSerializer.Deserialize<Dictionary<string, double>>(r.GetString(5))
                         ?? new Dictionary<string, double>();
            var cash = JsonSerializer.Deserialize<Dictionary<int, decimal>>(r.GetString(6))
                       ?? new Dictionary<int, decimal>();
            result.Add(new HistoryPoint
            {
                Tick = r.GetInt32(0),
                MoneySupply = (decimal)r.GetDouble(1),
                UnemploymentRate = r.GetDouble(2),
                Gini = r.GetDouble(3),
                PriceLevel = r.GetDouble(4),
                Prices = prices,
                BusinessCash = cash
            });
        }
        return result.Count > capacity ? result.Skip(result.Count - capacity).ToList() : result;
    }

    /// <summary>Полная очистка истории (Rebuild/Load — новый мир, старые точки не релевантны).</summary>
    public void ClearHistory()
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        Exec(conn, tx, "DELETE FROM AnalyticsHistory");
        UpsertMeta(conn, tx, HistoryPersistedTickMeta, "0");
        tx.Commit();
    }
}