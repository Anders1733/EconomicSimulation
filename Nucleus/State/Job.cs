namespace EconomicSimulation.Nucleus.State;

/// <summary>
/// Рабочее место. Может быть вакантным (WorkerId == null).
/// IsOwnerJob = владелец работает в собственном бизнесе (без зарплаты, берёт прибыль).
/// </summary>
public sealed class Job
{
    public int Id { get; init; }
    public int BusinessId { get; init; }
    public int? WorkerId { get; set; }
    public decimal Salary { get; set; }
    public bool IsOwnerJob { get; init; }
    public int VacantTicks { get; set; }   // сколько тиков вакансия пустует — для авто-повышения зарплаты

    public bool IsVacant => WorkerId is null;
}