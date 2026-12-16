using SchedulingSystem.Domain.Common;
using SchedulingSystem.Domain.Constants;

namespace SchedulingSystem.Domain.Entities;

/// <summary>
/// Запит працівника на вакантну зміну, яка перевищує його норму. Зміни без порушень працівник бере одразу,
/// тому запитів для них немає. Час зафіксовано: адміністратор схвалює саме те, на що погодився працівник.
/// </summary>
public class OpenShiftRequest : AuditableEntity
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateOnly Date { get; set; }

    public int ShiftTypeId { get; set; }
    public ShiftType? ShiftType { get; set; }

    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    public string Status { get; set; } = RequestStatuses.Pending;
    public string? ReviewComment { get; set; }
}
