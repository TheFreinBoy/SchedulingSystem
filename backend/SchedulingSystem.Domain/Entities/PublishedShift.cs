using SchedulingSystem.Domain.Common;

namespace SchedulingSystem.Domain.Entities;

/// <summary>
/// Зміна в останній опублікованій версії графіка. Працівники бачать лише ці записи, тому адміністратор
/// може змінювати чергові призначення (<see cref="ShiftAssignment"/>), не зачіпаючи оголошений графік.
/// </summary>
public class PublishedShift : AuditableEntity
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }

    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public int ShiftTypeId { get; set; }
    public ShiftType? ShiftType { get; set; }

    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}
