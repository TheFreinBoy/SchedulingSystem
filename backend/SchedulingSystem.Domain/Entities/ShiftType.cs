using SchedulingSystem.Domain.Common;

namespace SchedulingSystem.Domain.Entities;

public class ShiftType : AuditableEntity
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string ShortCode { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    public int PositionId { get; set; }
    public Position? Position { get; set; }

    public ICollection<ShiftStaffingNorm> StaffingNorms { get; set; } = [];
    public ICollection<ShiftStaffingException> StaffingExceptions { get; set; } = [];
    public ICollection<ShiftAssignment> ShiftAssignments { get; set; } = [];

    public double GetDurationHours() => ShiftTimeHelper.GetDurationHours(StartTime, EndTime);

    /// <summary>Потреба на дату: виняток має пріоритет над нормою дня тижня.</summary>
    public int GetRequiredStaffCount(DateOnly date) =>
        StaffingExceptions.FirstOrDefault(e => e.Date == date)?.RequiredStaffCount
        ?? StaffingNorms.FirstOrDefault(n => n.DayOfWeek == date.DayOfWeek)?.RequiredStaffCount
        ?? 0;
}
