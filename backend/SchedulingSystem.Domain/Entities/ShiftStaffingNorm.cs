namespace SchedulingSystem.Domain.Entities;

/// <summary>Скільки працівників потрібно на зміну у певний день тижня.</summary>
public class ShiftStaffingNorm
{
    public int ShiftTypeId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public int RequiredStaffCount { get; set; }
}
