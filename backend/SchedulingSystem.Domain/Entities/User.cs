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

    /// <summary>Пароль видав адміністратор: до його зміни система доступна лише для зміни пароля.</summary>
    public bool MustChangePassword { get; set; }

    /// <summary>Збільшується при зміні пароля чи блокуванні, після чого раніше видані токени не діють.</summary>
    public int TokenVersion { get; set; }

    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    /// <summary>Архівний працівник втрачає доступ, навіть якщо сам обліковий запис не заблоковано.</summary>
    public bool CanSignIn() => IsActive && (Employee is null || Employee.IsActive);

    public void SetPassword(string passwordHash, bool mustChange)
    {
        PasswordHash = passwordHash;
        MustChangePassword = mustChange;
        TokenVersion++;
    }
}
