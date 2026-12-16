namespace SchedulingSystem.Infrastructure.Security;

/// <summary>Назви полів усередині JWT.</summary>
public static class AppClaims
{
    public const string UserId = "sub";
    public const string Role = "role";
    public const string EmployeeId = "employee_id";
    public const string TokenVersion = "ver";
    public const string MustChangePassword = "must_change_password";
}
