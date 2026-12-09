using SchedulingSystem.Domain.Constants;

namespace SchedulingSystem.Domain.Entities;

public class Employee
{
    public const int DefaultMaxWeeklyHours = 40;
    public const int DefaultWorkDaysPattern = 5;
    public const int DefaultOffDaysPattern = 2;

    public int Id { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public string? MiddleName { get; set; }
    public required string Email { get; set; }
    public int MaxHoursPerWeek { get; set; } = DefaultMaxWeeklyHours;
    public int WorkDaysPattern { get; set; } = DefaultWorkDaysPattern;
    public int OffDaysPattern { get; set; } = DefaultOffDaysPattern;

    public bool IsActive { get; set; } = true;
    public string Role { get; set; } = UserRoles.Employee;
    public string? PasswordHash { get; set; }

    public int PositionId { get; set; }
    public Position? Position { get; set; }

    public ICollection<ShiftAssignment> ShiftAssignments { get; set; } = [];
    public ICollection<EmployeeAvailability> Availabilities { get; set; } = [];

    public string GetFullName() =>
        string.Join(" ", new[] { LastName, FirstName, MiddleName }.Where(s => !string.IsNullOrWhiteSpace(s)));

    public string GetShortName() => $"{LastName} {FirstName}".Trim();

    public int GetEffectiveMaxWeeklyHours() => MaxHoursPerWeek > 0 ? MaxHoursPerWeek : DefaultMaxWeeklyHours;

    public int GetEffectiveWorkDaysPattern() => WorkDaysPattern > 0 ? WorkDaysPattern : DefaultWorkDaysPattern;

    public int GetEffectiveOffDaysPattern() => OffDaysPattern > 0 ? OffDaysPattern : DefaultOffDaysPattern;
}
