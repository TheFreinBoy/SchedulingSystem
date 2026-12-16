using Microsoft.EntityFrameworkCore;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Repositories;

public class EmployeeAvailabilityRepository(ApplicationDbContext context) : IEmployeeAvailabilityRepository
{
    public async Task<IReadOnlyList<EmployeeAvailability>> GetAllWithDetailsAsync(
        int? employeeId = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.EmployeeAvailabilities
            .AsNoTracking()
            .Include(a => a.Employee)
                .ThenInclude(e => e!.Position)
            .Include(a => a.AbsenceType)
            .AsQueryable();

        if (employeeId.HasValue)
        {
            query = query.Where(a => a.EmployeeId == employeeId.Value);
        }

        return await query
            .OrderByDescending(a => a.StartDate)
            .ThenBy(a => a.Employee!.LastName)
            .ToListAsync(cancellationToken);
    }

    public Task<EmployeeAvailability?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.EmployeeAvailabilities
            .Include(a => a.Employee)
            .Include(a => a.AbsenceType)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<IReadOnlyList<EmployeeAvailability>> GetApprovedForColleaguesAsync(
        Employee employee,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default) =>
        await context.EmployeeAvailabilities
            .AsNoTracking()
            .Include(a => a.Employee)
            .Where(a => a.Status == RequestStatuses.Approved &&
                        a.EmployeeId != employee.Id &&
                        a.Employee!.PositionId == employee.PositionId &&
                        a.Employee.IsActive &&
                        a.StartDate <= endDate &&
                        a.EndDate >= startDate)
            .OrderBy(a => a.StartDate)
            .ToListAsync(cancellationToken);

    public Task<bool> HasOverlapAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return context.EmployeeAvailabilities.AnyAsync(
            a => (!excludeId.HasValue || a.Id != excludeId.Value) &&
                 a.EmployeeId == employeeId &&
                 a.Status != RequestStatuses.Rejected &&
                 a.StartDate <= endDate &&
                 a.EndDate >= startDate,
            cancellationToken);
    }

    public void Add(EmployeeAvailability availability) => context.EmployeeAvailabilities.Add(availability);

    public void Remove(EmployeeAvailability availability) => context.EmployeeAvailabilities.Remove(availability);
}
