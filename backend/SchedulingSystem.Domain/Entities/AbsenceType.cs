using SchedulingSystem.Domain.Common;

namespace SchedulingSystem.Domain.Entities;

/// <summary>Довідник причин відсутності (відпустка, лікарняний тощо).</summary>
public class AbsenceType : AuditableEntity
{
    public int Id { get; set; }
    public required string Name { get; set; }

    public ICollection<EmployeeAvailability> Availabilities { get; set; } = [];
}
