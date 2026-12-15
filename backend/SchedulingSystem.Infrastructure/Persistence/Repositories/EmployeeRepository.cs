using Microsoft.EntityFrameworkCore;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Repositories;

public class EmployeeRepository(ApplicationDbContext context) : IEmployeeRepository
{
    public async Task<IReadOnlyList<Employee>> GetAllWithWeekAssignmentsAsync(
        DateOnly weekStart,
        DateOnly weekEnd,
        CancellationToken cancellationToken = default)
    {
        return await context.Employees
            .AsNoTracking()
            .Include(e => e.Position)
            .Include(e => e.ShiftAssignments.Where(sa => sa.Date >= weekStart && sa.Date <= weekEnd))
            .OrderByDescending(e => e.IsActive)
            .ThenBy(e => e.LastName)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetActiveWithAvailabilitiesAsync(
        CancellationToken cancellationToken = default)
    {
        return await context.Employees
            .AsNoTracking()
            .Where(e => e.IsActive)
            .Include(e => e.Availabilities)
                .ThenInclude(a => a.AbsenceType)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetAllWithAvailabilitiesAsync(
        CancellationToken cancellationToken = default)
    {
        return await context.Employees
            .AsNoTracking()
            .Include(e => e.Availabilities)
                .ThenInclude(a => a.AbsenceType)
            .ToListAsync(cancellationToken);
    }

    public Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<Employee?> GetByIdWithAvailabilitiesAsync(int id, CancellationToken cancellationToken = default) =>
        context.Employees
            .AsNoTracking()
            .Include(e => e.Availabilities)
                .ThenInclude(a => a.AbsenceType)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default) =>
        context.Employees.AnyAsync(e => e.Id == id, cancellationToken);

    public Task<bool> ExistsByEmailAsync(
        string email,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.ToLower();
        return context.Employees.AnyAsync(
            e => (!excludeId.HasValue || e.Id != excludeId.Value) && e.Email.ToLower() == normalized,
            cancellationToken);
    }

    public void Add(Employee employee) => context.Employees.Add(employee);

    public void Remove(Employee employee) => context.Employees.Remove(employee);
}
