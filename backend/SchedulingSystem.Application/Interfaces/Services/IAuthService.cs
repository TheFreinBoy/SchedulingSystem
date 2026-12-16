using SchedulingSystem.Application.DTOs.Auth;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<UserProfileDto> GetProfileAsync(CancellationToken cancellationToken = default);

    /// <summary>Змінює пароль і видає новий токен: усі попередні перестають діяти.</summary>
    Task<AuthResponse> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>Чи діє ще токен: обліковий запис не заблоковано, а пароль відтоді не змінювали.</summary>
    Task<bool> IsSessionValidAsync(int userId, int tokenVersion, CancellationToken cancellationToken = default);
}
