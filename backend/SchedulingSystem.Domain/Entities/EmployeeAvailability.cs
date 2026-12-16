using SchedulingSystem.Domain.Common;
using SchedulingSystem.Domain.Constants;

namespace SchedulingSystem.Domain.Entities;

public class EmployeeAvailability : AuditableEntity
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public int AbsenceTypeId { get; set; }
    public AbsenceType? AbsenceType { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    public string? Comment { get; set; }

    public string Status { get; set; } = RequestStatuses.Approved;

    /// <summary>Пояснення адміністратора до рішення щодо запиту.</summary>
    public string? ReviewComment { get; set; }

    public int GetDaysCount() => EndDate.DayNumber - StartDate.DayNumber + 1;

    /// <summary>Чи звільняє відсутність працівника від змін цього дня: запит до схвалення нічого не змінює.</summary>
    public bool BlocksWorkOn(DateOnly date) =>
        Status == RequestStatuses.Approved && StartDate <= date && EndDate >= date;
}
