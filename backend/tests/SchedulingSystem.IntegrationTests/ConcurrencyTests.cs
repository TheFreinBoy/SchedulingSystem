using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SchedulingSystem.Application.Interfaces.Persistence;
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
