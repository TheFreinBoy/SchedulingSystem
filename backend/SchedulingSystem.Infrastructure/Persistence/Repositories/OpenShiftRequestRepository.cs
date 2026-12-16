using Microsoft.EntityFrameworkCore;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Repositories;

public class OpenShiftRequestRepository(ApplicationDbContext context) : IOpenShiftRequestRepository
{
    public Task<OpenShiftRequest?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.OpenShiftRequests
            .Include(r => r.Employee)
            .Include(r => r.ShiftType)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<OpenShiftRequest>> GetForEmployeeAsync(
        int employeeId,
        DateOnly fromDate,
        CancellationToken cancellationToken = default) =>
        await context.OpenShiftRequests
            .AsNoTracking()
            .Where(r => r.EmployeeId == employeeId && r.Date >= fromDate)
            .OrderBy(r => r.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OpenShiftRequest>> GetPendingAsync(
        DateOnly fromDate,
        CancellationToken cancellationToken = default) =>
        await context.OpenShiftRequests
            .AsNoTracking()
            .Include(r => r.Employee)
            .Include(r => r.ShiftType)
                .ThenInclude(st => st!.Position)
            .Where(r => r.Status == RequestStatuses.Pending && r.Date >= fromDate)
            .OrderBy(r => r.Date)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);

    public Task<List<OpenShiftRequest>> GetTrackedPendingAsync(
        DateOnly date,
        int shiftTypeId,
        CancellationToken cancellationToken = default) =>
        context.OpenShiftRequests
            .Where(r => r.Status == RequestStatuses.Pending && r.Date == date && r.ShiftTypeId == shiftTypeId)
            .ToListAsync(cancellationToken);

    public void Add(OpenShiftRequest request) => context.OpenShiftRequests.Add(request);

    public void Remove(OpenShiftRequest request) => context.OpenShiftRequests.Remove(request);
}
