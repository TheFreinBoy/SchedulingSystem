using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

internal static class PasswordPolicy
{
    private const int MinLength = 8;

    // Обмеження згори не дає навантажити сервер хешуванням величезних рядків.
    public const int MaxLength = 128;

    public static void EnsureValid(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinLength)
            throw new DomainValidationException($"Пароль має містити щонайменше {MinLength} символів.");

        if (password.Length > MaxLength)
            throw new DomainValidationException($"Пароль не може бути довшим за {MaxLength} символів.");
    }
}
