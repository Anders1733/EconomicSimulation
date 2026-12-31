namespace EconomicSimulation.Nucleus.Ports;

/// <summary>
/// Порт «ядра» (GOD): источник имён для сущностей мира.
/// Ядро зависит только от этого контракта; реализация живёт в орбите
/// персистентности (Orbits/Persistence/NameGenerator), а композиционный
/// корень (Program.cs) подключает орбиту к ядру.
/// </summary>
public interface INameSource
{
    /// <summary>Следующее имя для категории (например, "FirstName").</summary>
    string Next(string category);
}