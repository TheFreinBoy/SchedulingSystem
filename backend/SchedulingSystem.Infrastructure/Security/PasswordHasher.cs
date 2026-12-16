using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SchedulingSystem.Application.Interfaces.Security;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Security;

/// <summary>PBKDF2-HMAC-SHA512 з випадковою сіллю (реалізація ASP.NET Core Identity).</summary>
public class PasswordHasher : IPasswordHasher
{
    private const int TemporaryPasswordLength = 12;
    private const string TemporaryPasswordAlphabet = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKMNPQRSTUVWXYZ23456789";

    // Кількість ітерацій за рекомендацією OWASP для PBKDF2-HMAC-SHA512.
    private readonly PasswordHasher<User> _hasher =
        new(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));

    // Реалізація Identity не використовує самого користувача, він потрібен лише для сигнатури.
    public string Hash(string password) => _hasher.HashPassword(null!, password);

    public bool Verify(string passwordHash, string password)
    {
        try
        {
            return _hasher.VerifyHashedPassword(null!, passwordHash, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            // Хеш невідомого формату не має підходити до жодного пароля.
            return false;
        }
    }

    public string GenerateTemporaryPassword() =>
        RandomNumberGenerator.GetString(TemporaryPasswordAlphabet, TemporaryPasswordLength);
}
