namespace SchedulingSystem.Domain.Entities;

/// <summary>Виняток із тижневої норми на конкретну дату (свято, інвентаризація тощо).</summary>
public class ShiftStaffingException
{
    public int ShiftTypeId { get; set; }
    public DateOnly Date { get; set; }
    public int RequiredStaffCount { get; set; }
    public string? Comment { get; set; }
}
