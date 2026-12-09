namespace SchedulingSystem.Domain.Entities;

public class EmployeeAvailability
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    public required string Reason { get; set; }

    public int GetDaysCount() => EndDate.DayNumber - StartDate.DayNumber + 1;

    public bool ContainsDate(DateOnly date) => StartDate <= date && EndDate >= date;
}
