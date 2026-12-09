namespace SchedulingSystem.Domain.Entities;

public class ShiftType
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string ShortCode { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int RequiredStaffCount { get; set; }

    public int PositionId { get; set; }
    public Position? Position { get; set; }

    public ICollection<ShiftAssignment> ShiftAssignments { get; set; } = [];

    public static double CalculateDurationHours(TimeSpan start, TimeSpan end) =>
        end >= start
            ? (end - start).TotalHours
            : (TimeSpan.FromHours(24) - start + end).TotalHours;

    public double GetDurationHours() => CalculateDurationHours(StartTime, EndTime);

    public (DateTime Start, DateTime End) GetShiftWindow(DateOnly date)
    {
        var start = date.ToDateTime(TimeOnly.FromTimeSpan(StartTime));
        return (start, start.AddHours(GetDurationHours()));
    }

    public int GetEffectiveRequiredStaffCount() => Math.Max(1, RequiredStaffCount);
}
