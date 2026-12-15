using SchedulingSystem.Domain.Common;

namespace SchedulingSystem.Domain.Entities;

public class ShiftType : AuditableEntity
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string ShortCode { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int RequiredStaffCount { get; set; }

    public int PositionId { get; set; }
    public Position? Position { get; set; }

    public ICollection<ShiftAssignment> ShiftAssignments { get; set; } = [];

    public double GetDurationHours() => ShiftTimeHelper.GetDurationHours(StartTime, EndTime);

    public int GetEffectiveRequiredStaffCount() => Math.Max(1, RequiredStaffCount);
}
