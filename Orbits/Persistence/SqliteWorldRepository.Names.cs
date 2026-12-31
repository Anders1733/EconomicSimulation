using Microsoft.Data.Sqlite;

namespace EconomicSimulation.Orbits.Persistence;

public sealed partial class SqliteWorldRepository
{
    /// <summary>
    /// Сеет стартовый справочник имён (таблица NameLookup). Данные и SQL —
    /// зона ответственности орбиты персистентности; ядро (через порт
    /// IWorldRepository.SeedNames) лишь инициирует заполнение.
    /// </summary>
    public void SeedNames()
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();

        InsertNames(conn, tx, "FirstName",
            "Иван", "Пётр", "Евгений", "Николай", "Олег", "Андрей", "Дмитрий",
            "Муххамед", "Сергей", "Мастурбек", "Алексей", "Геннадий", "Владимир",
            "Никита", "Михаил", "Ашот", "Сильвестр");
        InsertNames(conn, tx, "LastName",
            "Иванов", "Петров", "Сидоров", "Хуесосов", "Смирнов", "Пидоров",
            "Морозов", "Новиков", "Фёдоров", "Ебланов", "Попов", "Лебедев", "Блядов", "Пенисный", "Писик");

        tx.Commit();
    }

    private static void InsertNames(SqliteConnection conn, SqliteTransaction tx,
                                    string category, params string[] values)
    {
        foreach (var v in values)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO NameLookup (Category, Value) VALUES ($c, $v)";
            cmd.Parameters.AddWithValue("$c", category);
            cmd.Parameters.AddWithValue("$v", v);
            cmd.ExecuteNonQuery();
        }
    }
}