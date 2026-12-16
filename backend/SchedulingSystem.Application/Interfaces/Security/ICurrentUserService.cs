namespace SchedulingSystem.Application.Interfaces.Security;

/// <summary>Користувач, від імені якого виконується поточний запит.</summary>
public interface ICurrentUserService
{
    int UserId { get; }

    /// <summary>Працівник, пов'язаний з обліковим записом. Адміністратор може його не мати.</summary>
    int? EmployeeId { get; }

    bool IsAdmin { get; }
}
