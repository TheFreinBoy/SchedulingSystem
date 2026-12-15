using System.Diagnostics.CodeAnalysis;
using SchedulingSystem.Domain.Common;
using SchedulingSystem.Domain.Constants;

namespace SchedulingSystem.Domain.Entities;

public class ShiftAssignment : AuditableEntity
{
    public ShiftAssignment()
    {
    }

    [SetsRequiredMembers]
    public ShiftAssignment(DateOnly date, ShiftType shiftType, int? employeeId, string status)
    {
        Date = date;
        EmployeeId = employeeId;
        Status = status;
        ApplyShiftType(shiftType);
    }

    public int Id { get; set; }
    public DateOnly Date { get; set; }

    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public int ShiftTypeId { get; set; }
    public ShiftType? ShiftType { get; set; }

    /// <summary>Час зміни на момент призначення: подальші зміни типу зміни не переписують історію.</summary>
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    public required string Status { get; set; } = ShiftAssignmentStatuses.Generated;

    public void ApplyShiftType(ShiftType shiftType)
    {
        ShiftTypeId = shiftType.Id;
        StartTime = shiftType.StartTime;
        EndTime = shiftType.EndTime;
    }

    public double GetDurationHours() => ShiftTimeHelper.GetDurationHours(StartTime, EndTime);

    public (DateTime Start, DateTime End) GetShiftWindow() => ShiftTimeHelper.GetWindow(Date, StartTime, EndTime);
}
