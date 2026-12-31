using EconomicSimulation.Nucleus.State;
using EconomicSimulation.Nucleus.Constants;
using EconomicSimulation.Nucleus.Money;
using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text.Json;

namespace EconomicSimulation.Orbits.Persistence;

public sealed partial class SqliteWorldRepository
{
    // ---------- MoneyLedger persistence ----------

    /// <summary>
    /// Инкрементальное сохранение журнала: в MoneyLedger дописываются только записи,
    /// появившиеся после последнего сохранения (счётчик — в Meta 'LedgerPersistedCount').
    /// Если журнал очищен/обрезан (записей меньше, чем сохранено) — полная перезапись.
    /// </summary>
    private static void PersistLedger(SqliteConnection c, SqliteTransaction tx, World world)
    {
        var persistedRaw = GetMeta(c, "LedgerPersistedCount");
        if (!int.TryParse(persistedRaw, out var persistedCount)) persistedCount = 0;

        var entries = world.Ledger.Entries;
        var count = entries.Count;

        if (persistedCount > count)
        {
            // Журнал очищен или обрезан — полная перезапись таблицы.
            Exec(c, tx, "DELETE FROM MoneyLedger");
            InsertLedgerRange(c, tx, entries, 0, count);
            UpsertMeta(c, tx, "LedgerPersistedCount", count.ToString());
            return;
        }

        if (persistedCount < count)
        {
            // Инкрементально: дописываем только новые хвостовые записи.
            InsertLedgerRange(c, tx, entries, persistedCount, count);
            UpsertMeta(c, tx, "LedgerPersistedCount", count.ToString());
        }
        // persistedCount == count → нечего дописывать.
    }

    private static void InsertLedgerRange(SqliteConnection c, SqliteTransaction tx,
        IReadOnlyList<LedgerEntry> entries, int start, int end)
    {
        const string sql = @"INSERT INTO MoneyLedger (Tick, [From], [To], Amount, Reason, Source)
                             VALUES ($tick, $from, $to, $amount, $reason, $source)";

        for (var i = start; i < end; i++)
        {
            var e = entries[i];
            using var cmd = c.CreateCommand();   // новый command на каждую запись:
            cmd.Transaction = tx;                // иначе параметры накапливаются между итерациями
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("$tick", e.Tick);
            cmd.Parameters.AddWithValue("$from", e.From);
            cmd.Parameters.AddWithValue("$to", e.To);
            cmd.Parameters.AddWithValue("$amount", (double)e.Amount);
            cmd.Parameters.AddWithValue("$reason", e.Reason);
            cmd.Parameters.AddWithValue("$source", e.SourceSystem);
            cmd.ExecuteNonQuery();
        }
    }

    private static void LoadLedger(SqliteConnection c, World w)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT Tick, [From], [To], Amount, Reason, Source
                            FROM MoneyLedger ORDER BY Id";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            w.Ledger.Record(new LedgerEntry(
                r.GetInt32(0),
                r.GetString(1),
                r.GetString(2),
                (decimal)r.GetDouble(3),
                r.GetString(4),
                r.GetString(5)));
        }

        // Синхронизируем счётчик персистентности с фактическим числом загруженных записей,
        // чтобы следующий Save не задвоил уже сохранённые записи.
        using var meta = c.CreateCommand();
        meta.CommandText = "UPDATE Meta SET Value = $v WHERE Key = 'LedgerPersistedCount'";
        meta.Parameters.AddWithValue("$v", w.Ledger.Count.ToString());
        meta.ExecuteNonQuery();
    }

}
