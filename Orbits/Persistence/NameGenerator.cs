using EconomicSimulation.Nucleus.Ports;
using EconomicSimulation.Nucleus.State;
using Microsoft.Data.Sqlite;

namespace EconomicSimulation.Orbits.Persistence;

/// <summary>
/// Достаёт детерминированные имена из таблицы NameLookup.
/// Выбор имени идёт через сериализуемый PRNG (DeterministicRandom), а не SQL RANDOM(),
/// чтобы save/load и повторные прогоны давали одинаковый результат.
/// На каждый вызов открывает собственное соединение — безопасно к Dispose вызывающего.
/// </summary>
public sealed class NameGenerator : INameSource
{
    private readonly string _connectionString;
    private readonly DeterministicRandom _rng;

    public NameGenerator(string connectionString, ulong seed = 42UL) =>
        (_connectionString, _rng) = (connectionString, new DeterministicRandom(seed));

    public string Next(string category)
    {
        try
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Value FROM NameLookup WHERE Category = $cat";
            cmd.Parameters.AddWithValue("$cat", category);

            using var reader = cmd.ExecuteReader();
            var values = new List<string>();
            while (reader.Read())
                values.Add(reader.GetString(0));

            if (values.Count > 0)
                return values[_rng.NextInt(0, values.Count)];
        }
        catch
        {
            // Справочник ещё не засеян или БД недоступна — используем fallback.
        }

        return Fallback(category);
    }

    private string Fallback(string category) => category switch
    {
        "FirstName" => $"Name{_rng.NextInt(1, 9999)}",
        "LastName" => $"Family{_rng.NextInt(1, 9999)}",
        _ => $"Auto{_rng.NextInt(1, 9999)}"
    };
}