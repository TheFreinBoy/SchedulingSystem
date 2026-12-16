using SchedulingSystem.Application.DTOs.Auth;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Security;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

public class AuthService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator tokenGenerator,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork) : IAuthService
{
    private static string? _dummyHash;

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email?.Trim() ?? string.Empty;
        var password = request.Password ?? string.Empty;

        var user = password.Length <= PasswordPolicy.MaxLength
            ? await userRepository.GetByEmailAsync(email, cancellationToken)
            : null;

        // Для невідомого Email теж рахується хеш: інакше за часом відповіді видно, хто зареєстрований.
        var passwordHash = user?.PasswordHash
            ?? (_dummyHash ??= passwordHasher.Hash(passwordHasher.GenerateTemporaryPassword()));

        bool passwordMatches = password.Length <= PasswordPolicy.MaxLength && passwordHasher.Verify(passwordHash, password);

        if (user == null || !passwordMatches)
            throw new AuthenticationFailedException("Неправильний Email або пароль.");

        if (!user.CanSignIn())
            throw new ForbiddenAccessException("Доступ до системи закрито. Зверніться до адміністратора.");

        return BuildResponse(user);
    }

    public async Task<UserProfileDto> GetProfileAsync(CancellationToken cancellationToken = default) =>
        MapProfile(await GetCurrentUserAsync(cancellationToken));

    public async Task<AuthResponse> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        PasswordPolicy.EnsureValid(request.NewPassword);

        var user = await GetCurrentUserAsync(cancellationToken);
        var currentPassword = request.CurrentPassword ?? string.Empty;

        if (currentPassword.Length > PasswordPolicy.MaxLength || !passwordHasher.Verify(user.PasswordHash, currentPassword))
            throw new DomainValidationException("Поточний пароль неправильний.");

        if (request.NewPassword == currentPassword)
            throw new DomainValidationException("Новий пароль має відрізнятися від поточного.");

        user.SetPassword(passwordHasher.Hash(request.NewPassword), mustChange: false);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BuildResponse(user);
    }

    public async Task<bool> IsSessionValidAsync(
        int userId,
        int tokenVersion,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        return user != null && user.CanSignIn() && user.TokenVersion == tokenVersion;
    }

    private async Task<User> GetCurrentUserAsync(CancellationToken cancellationToken) =>
        await userRepository.GetByIdAsync(currentUser.UserId, cancellationToken)
        ?? throw new AuthenticationFailedException("Увійдіть у систему ще раз.");

    private AuthResponse BuildResponse(User user)
    {
        var token = tokenGenerator.Generate(user);
        return new AuthResponse(token.Value, token.ExpiresAt, MapProfile(user));
    }

    private static UserProfileDto MapProfile(User user) =>
        new(
            user.Id,
            user.Email,
            user.Role,
            user.Employee?.GetFullName() ?? "Адміністратор",
            user.EmployeeId,
            user.Employee?.Position?.Name,
            user.MustChangePassword);
}
