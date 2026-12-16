using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.UnitTests.Support;

/// <summary>Короткі конструктори сутностей для тестів.</summary>
internal static class Build
{
    public const int PositionId = 1;

    /// <summary>Понеділок, від якого відраховуються дати в тестах.</summary>
    public static readonly DateOnly Monday = new(2027, 3, 1);

    public static Employee Employee(int id, int work = 5, int off = 2, int maxHours = 40, int positionId = PositionId) =>
        new()
        {
            Id = id,
            FirstName = $"Ім'я{id}",
            LastName = $"Прізвище{id}",
            Email = $"employee{id}@example.test",
            PositionId = positionId,
            WorkDaysPattern = work,
            OffDaysPattern = off,
            MaxHoursPerWeek = maxHours
        };

    public static ShiftType ShiftType(
        int id,
        string start = "08:00",
        string end = "16:00",
        int staff = 1,
        int weekendStaff = -1,
        int positionId = PositionId)
    {
        var shiftType = new ShiftType
        {
            Id = id,
            Name = $"Зміна {id}",
            ShortCode = $"З{id}",
            StartTime = TimeOnly.Parse(start),
            EndTime = TimeOnly.Parse(end),
            PositionId = positionId,
            Position = new Position { Id = positionId, Name = $"Посада {positionId}" }
        };

        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            bool isWeekend = day is DayOfWeek.Saturday or DayOfWeek.Sunday;
            shiftType.StaffingNorms.Add(new ShiftStaffingNorm
            {
                ShiftTypeId = id,
                DayOfWeek = day,
                RequiredStaffCount = isWeekend && weekendStaff >= 0 ? weekendStaff : staff
            });
        }

        return shiftType;
    }

    private static int _nextAssignmentId = 1;

    public static ShiftAssignment Assignment(
        DateOnly date,
        ShiftType shiftType,
        int? employeeId,
        string status = ShiftAssignmentStatuses.Generated) =>
        new(date, shiftType, employeeId, status) { Id = Interlocked.Increment(ref _nextAssignmentId) };

    public static EmployeeAvailability Absence(
        Employee employee,
        DateOnly start,
        DateOnly end,
        string status = RequestStatuses.Approved)
    {
        var absence = new EmployeeAvailability
        {
            EmployeeId = employee.Id,
            StartDate = start,
            EndDate = end,
            Status = status,
            AbsenceType = new AbsenceType { Name = "Відпустка" }
        };
        employee.Availabilities.Add(absence);
        return absence;
    }
}
