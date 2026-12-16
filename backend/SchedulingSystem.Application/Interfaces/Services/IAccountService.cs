using SchedulingSystem.Application.DTOs.Auth;
using SchedulingSystem.Application.DTOs.Common;

namespace SchedulingSystem.Application.Interfaces.Services;

/// <summary>Керування доступом працівників до системи.</summary>
public interface IAccountService
{
    /// <summary>Створює обліковий запис або скидає пароль наявного (зокрема розблоковує його).</summary>
    Task<AccountCredentialsDto> GrantAccessAsync(int employeeId, CancellationToken cancellationToken = default);

    Task<ActionMessageResponse> RevokeAccessAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Створює першого адміністратора, якщо в системі ще немає жодного.</summary>
    Task<bool> EnsureInitialAdminAsync(string email, string password, CancellationToken cancellationToken = default);
}
