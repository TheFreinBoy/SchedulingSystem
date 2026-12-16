using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace SchedulingSystem.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    private const int MinKeyBytes = 32;

    public string Issuer { get; init; } = "SchedulingSystem";
    public string Audience { get; init; } = "SchedulingSystem.Client";
    public int ExpirationMinutes { get; init; } = 480;

    /// <summary>Секретний ключ підпису. Зберігається в user-secrets або змінних середовища, не в репозиторії.</summary>
    public string Key { get; init; } = string.Empty;

    public SymmetricSecurityKey GetSigningKey() => new(Encoding.UTF8.GetBytes(Key));

    public static JwtOptions Load(IConfiguration configuration)
    {
        var options = configuration.GetSection(SectionName).Get<JwtOptions>() ?? new JwtOptions();

        if (Encoding.UTF8.GetByteCount(options.Key) < MinKeyBytes)
        {
            throw new InvalidOperationException(
                $"Не задано ключ підпису JWT (мінімум {MinKeyBytes} байти). Виконайте: " +
                "dotnet user-secrets set \"Jwt:Key\" \"<випадковий рядок>\" --project backend/SchedulingSystem.Api");
        }

        return options;
    }
}
