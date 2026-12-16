namespace SchedulingSystem.Application.DTOs.Auth;

public record LoginRequest(string Email, string Password);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public record UserProfileDto(
    int Id,
    string Email,
    string Role,
    string DisplayName,
    int? EmployeeId,
    string? PositionName,
    bool MustChangePassword);

public record AuthResponse(string Token, DateTime ExpiresAt, UserProfileDto User);

/// <param name="TemporaryPassword">Повертається лише один раз: у базі зберігається тільки хеш.</param>
public record AccountCredentialsDto(string Email, string TemporaryPassword);
