using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Exceptions;
using SchedulingSystem.Infrastructure.Persistence;

namespace SchedulingSystem.IntegrationTests;

public class ConcurrencyTests(ApiFixture api) : ApiTestBase(api)
{
    [Fact]
    public async Task Deadlock_becomes_a_conflict_instead_of_a_server_error()
    {
        int positionId = await Api.CreatePositionAsync();
        int first = await Api.CreateEmployeeAsync(positionId);
        int second = await Api.CreateEmployeeAsync(positionId);

        await using var scopeA = Api.Services.CreateAsyncScope();
        await using var scopeB = Api.Services.CreateAsyncScope();

        // Кожна транзакція тримає свого працівника і чекає на чужого.
        await LockAsync(scopeA, first);
        await LockAsync(scopeB, second);
        var errors = await Task.WhenAll(SaveAsync(scopeA, second), SaveAsync(scopeB, first));

        Assert.IsType<ConflictException>(Assert.Single(errors, e => e is not null));
    }

    /// <summary>Обидва прочитали вакансію вільною. Другий не має витіснити першого в жодній із версій графіка.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Vacancy_read_as_free_cannot_be_overwritten(bool published)
    {
        int positionId = await Api.CreatePositionAsync();
        int first = await Api.CreateEmployeeAsync(positionId);
        int second = await Api.CreateEmployeeAsync(positionId);
        int shiftTypeId = await Api.CreateShiftTypeAsync(positionId);
        (await AssignAsync(Monday, null, shiftTypeId)).EnsureSuccessStatusCode();
        (await Client.PostAsJsonAsync(
            "api/PublishedSchedule",
            new { startDate = Monday, endDate = Monday, positionId })).EnsureSuccessStatusCode();

        await using var scopeA = Api.Services.CreateAsyncScope();
        await using var scopeB = Api.Services.CreateAsyncScope();
        await FillVacancyAsync(scopeA, shiftTypeId, first, published);
        await FillVacancyAsync(scopeB, shiftTypeId, second, published);

        await scopeA.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        await Assert.ThrowsAsync<ConflictException>(
            () => scopeB.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync());
    }

    private static async Task FillVacancyAsync(AsyncServiceScope scope, int shiftTypeId, int employeeId, bool published)
    {
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (published)
        {
            (await context.PublishedShifts.SingleAsync(s => s.ShiftTypeId == shiftTypeId)).EmployeeId = employeeId;
            return;
        }

        var assignment = await context.ShiftAssignments.SingleAsync(s => s.ShiftTypeId == shiftTypeId);
        assignment.EmployeeId = employeeId;
        assignment.Status = ShiftAssignmentStatuses.Manual;
    }

    private static async Task LockAsync(AsyncServiceScope scope, int employeeId)
    {
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database;
        await database.BeginTransactionAsync();
        await database.ExecuteSqlAsync($"UPDATE employees SET middle_name = 'A' WHERE id = {employeeId}");
    }

    private static async Task<Exception?> SaveAsync(AsyncServiceScope scope, int employeeId)
    {
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var employee = await context.Employees.SingleAsync(e => e.Id == employeeId);
        employee.MiddleName = "B";

        var error = await Record.ExceptionAsync(
            () => scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync());

        // Відкат звільняє рядок, на який чекає друга транзакція.
        await context.Database.RollbackTransactionAsync();
        return error;
    }
}
