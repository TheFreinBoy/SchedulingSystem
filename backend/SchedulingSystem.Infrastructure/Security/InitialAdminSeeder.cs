using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Infrastructure.Security;

/// <summary>
/// Під час запуску створює першого адміністратора з InitialAdmin:Email та InitialAdmin:Password,
/// якщо в базі ще немає жодного. Пароль потрібно змінити при першому вході.
/// </summary>
public class InitialAdminSeeder(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<InitialAdminSeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var email = configuration["InitialAdmin:Email"];
        var password = configuration["InitialAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var accounts = scope.ServiceProvider.GetRequiredService<IAccountService>();

            if (await accounts.EnsureInitialAdminAsync(email, password, cancellationToken))
                logger.LogInformation("Створено першого адміністратора: {Email}", email);
        }
        catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException { InnerException: NpgsqlException })
        {
            // Без бази чи міграцій API все одно запускається, як і раніше, а причина видна в журналі.
            logger.LogError(ex, "Не вдалося створити адміністратора: перевірте підключення до бази та міграції.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
