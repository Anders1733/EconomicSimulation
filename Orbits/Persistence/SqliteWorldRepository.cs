using EconomicSimulation.Nucleus.Constants;
using EconomicSimulation.Nucleus.Money;
using EconomicSimulation.Nucleus.Ports;
using EconomicSimulation.Nucleus.State;
using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text.Json;

namespace EconomicSimulation.Orbits.Persistence;

public sealed partial class SqliteWorldRepository : IWorldRepository
{
    private readonly string _connectionString;

    public SqliteWorldRepository(string dbPath)
    {
        _connectionString = $"Data Source={dbPath}";
        EnsureSchema();
    }

    /// <summary>Возвращает УЖЕ ОТКРЫТОЕ соединение. Вызывающий обязан его Dispose.</summary>
    public SqliteConnection OpenConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    /// <summary>Строка подключения — для сервисов вроде NameGenerator, которым нужны свои соединения.</summary>
    public string ConnectionString => _connectionString;

    // ---------- Порт IWorldRepository: Meta Key/Value ----------

    /// <summary>Чтение значения из Meta (например, настройки симуляции для UI).</summary>
    public string? GetMeta(string key)
    {
        using var conn = OpenConnection();
        return GetMeta(conn, key);
    }

    /// <summary>Запись значения в Meta (идемпотентный upsert).</summary>
    public void UpsertMeta(string key, string value)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        UpsertMeta(conn, tx, key, value);
        tx.Commit();
    }

    public void Save(World world)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();

        Exec(conn, tx, "DELETE FROM Resources");
        Exec(conn, tx, "DELETE FROM Residents");
        Exec(conn, tx, "DELETE FROM Businesses");
        Exec(conn, tx, "DELETE FROM Jobs");
        Exec(conn, tx, "DELETE FROM Cartels");
        Exec(conn, tx, "DELETE FROM CartelMembers");
        Exec(conn, tx, "DELETE FROM Government");

        foreach (var r in world.Resources)
            InsertResource(conn, tx, r);

        foreach (var r in world.Residents)
            InsertResident(conn, tx, r);

        foreach (var b in world.Businesses)
        {
            InsertBusiness(conn, tx, b);
            foreach (var j in b.Jobs)
                InsertJob(conn, tx, j);
        }

        foreach (var c in world.Cartels)
        {
            InsertCartel(conn, tx, c);
            foreach (var bizId in c.MemberBusinessIds)
                InsertCartelMember(conn, tx, c.Id, bizId);
        }

        InsertGovernment(conn, tx, world.Government);

        UpsertMeta(conn, tx, "Tick", world.Tick.ToString());
        UpsertMeta(conn, tx, "NextResidentId", world.NextResidentId.ToString());
        UpsertMeta(conn, tx, "NextBusinessId", world.NextBusinessId.ToString());
        UpsertMeta(conn, tx, "NextJobId", world.NextJobId.ToString());
        UpsertMeta(conn, tx, "NextCartelId", world.NextCartelId.ToString());
        UpsertMeta(conn, tx, "RngState", world.Rng.State.ToString());
        UpsertMeta(conn, tx, "ExternalSector", ((double)world.ExternalSector).ToString("R", CultureInfo.InvariantCulture));
        UpsertMeta(conn, tx, "TechLevel",
            world.TechLevel.ToString("R", CultureInfo.InvariantCulture));
        UpsertMeta(conn, tx, "DebugFlags", JsonSerializer.Serialize(world.Debug));

        PersistLedger(conn, tx, world);

        tx.Commit();
    }

    public World? Load()
    {
        using var conn = OpenConnection();
        if (!TableHasRows(conn, "Resources")) return null;

        var world = new World
        {
            Tick = int.Parse(GetMeta(conn, "Tick") ?? "0"),
            NextResidentId = int.Parse(GetMeta(conn, "NextResidentId") ?? "1"),
            NextBusinessId = int.Parse(GetMeta(conn, "NextBusinessId") ?? "1"),
            NextJobId = int.Parse(GetMeta(conn, "NextJobId") ?? "1"),
            NextCartelId = int.Parse(GetMeta(conn, "NextCartelId") ?? "1")
        };
        if (GetMeta(conn, "DebugFlags") is string debugJson)
        {
            var flags = JsonSerializer.Deserialize<DebugFlags>(debugJson);
            if (flags is not null) world.Debug = flags;
        }
        if (GetMeta(conn, "RngState") is string rngState && ulong.TryParse(rngState, out var rngVal))
            world.Rng.State = rngVal;
        if (GetMeta(conn, "TechLevel") is string techStr &&
            double.TryParse(techStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var techVal))
        {
            world.TechLevel = techVal;
        }
        if (GetMeta(conn, "ExternalSector") is string extStr &&
            double.TryParse(extStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var extVal))
            world.ExternalSector = (decimal)extVal;
        LoadResources(conn, world);
        LoadResidents(conn, world);
        LoadBusinesses(conn, world);
        LoadJobs(conn, world);
        LoadCartels(conn, world);
        LoadGovernment(conn, world);
        LoadLedger(conn, world);
        ReconstructResidentOwnership(world);
        EnsureReferentialIntegrity(world);

        return world;
    }

    // ---------- Utility ----------

    private static void Exec(SqliteConnection c, SqliteTransaction tx, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static bool TableHasRows(SqliteConnection c, string table)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(1) FROM {table}";
        return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
    }

    private static string? GetMeta(SqliteConnection c, string key)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Value FROM Meta WHERE Key = $k";
        cmd.Parameters.AddWithValue("$k", key);
        return cmd.ExecuteScalar() as string;
    }

}
