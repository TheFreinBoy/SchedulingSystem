using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SchedulingSystem.Infrastructure.Persistence;

namespace SchedulingSystem.IntegrationTests;

/// <summary>
/// Запускає справжній API на тимчасовій базі PostgreSQL із випадковою назвою, яка видаляється після тестів.
/// Сервер береться зі змінної TEST_DB_CONNECTION або з user-secrets проєкту API, назва бази завжди замінюється.
/// </summary>
public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static int _counter;

    public string ConnectionString { get; } = BuildTestConnectionString();

    public HttpClient Client { get; private set; } = null!;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Поза Development user-secrets не завантажуються, тож робоча база недосяжна навіть через помилку в налаштуваннях.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
    }

    public async Task InitializeAsync()
    {
        Client = CreateClient();

        await using var scope = Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var expected = new NpgsqlConnectionStringBuilder(ConnectionString).Database;
        if (context.Database.GetDbConnection().Database != expected)
            throw new InvalidOperationException("Тести підключені не до тимчасової бази.");

        await context.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var scope = Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
    }

    public static string BuildTestConnectionString()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(Assembly.Load("SchedulingSystem.Api"), optional: true)
            .Build();

        var source = Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Задайте TEST_DB_CONNECTION або user-secret ConnectionStrings:DefaultConnection для SchedulingSystem.Api.");

        return new NpgsqlConnectionStringBuilder(source)
        {
            Database = $"scheduling_tests_{Guid.NewGuid():N}",
            Pooling = false
        }.ConnectionString;
    }

    /// <summary>Виконує SQL напряму, в обхід застосунку, щоб перевірити захист самої бази.</summary>
    public async Task<int> ExecuteSqlAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteNonQueryAsync();
    }

    // --- Підготовка даних через API. Кожен тест створює власну посаду, тому тести не заважають одне одному.

    public static string Unique(string prefix) => $"{prefix} {Interlocked.Increment(ref _counter)}";

    public async Task<int> CreatePositionAsync(string? name = null) =>
        await PostForIdAsync("Positions", new { name = name ?? Unique("Посада") });

    public async Task<int> CreateEmployeeAsync(int positionId, string? email = null) =>
        await PostForIdAsync("Employees", new
        {
            firstName = "Ім'я",
            lastName = Unique("Прізвище"),
            email = email ?? $"user{Interlocked.Increment(ref _counter)}@example.test",
            maxHoursPerWeek = 40,
            positionId,
            workDaysPattern = 5,
            offDaysPattern = 2
        });

    public async Task<int> CreateShiftTypeAsync(int positionId, int staff = 1, string code = "Р") =>
        await PostForIdAsync("ShiftTypes", ShiftType(positionId, staff, code));

    public static object ShiftType(int positionId, int staff = 1, string code = "Р", string start = "08:00:00", string end = "16:00:00") =>
        new
        {
            name = "Ранкова",
            shortCode = code,
            startTime = start,
            endTime = end,
            weekdayStaffCounts = Enumerable.Repeat(staff, 7),
            positionId
        };

    private async Task<int> PostForIdAsync(string path, object body)
    {
        var response = await Client.PostAsJsonAsync($"api/{path}", body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    private sealed record IdResponse(int Id);
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "API";
}
