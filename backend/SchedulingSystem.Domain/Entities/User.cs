using SchedulingSystem.Domain.Common;
using SchedulingSystem.Domain.Constants;

namespace SchedulingSystem.Domain.Entities;

/// <summary>
/// Обліковий запис для входу. Для ролі <see cref="UserRoles.Employee"/> зв'язок із працівником обов'язковий,
/// адміністратор може не бути працівником.
/// </summary>
public class User : AuditableEntity
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required string Role { get; set; }
    public bool IsActive { get; set; } = true;

    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }
}
