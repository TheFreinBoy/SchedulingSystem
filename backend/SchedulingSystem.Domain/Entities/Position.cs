using SchedulingSystem.Domain.Common;

namespace SchedulingSystem.Domain.Entities;

public class Position : AuditableEntity
{
    public int Id { get; set; }
    public required string Name { get; set; }

    public ICollection<Employee> Employees { get; set; } = [];
    public ICollection<ShiftType> ShiftTypes { get; set; } = [];
}
