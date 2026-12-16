using Microsoft.EntityFrameworkCore;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Repositories;

public class ShiftAssignmentRepository(ApplicationDbContext context) : IShiftAssignmentRepository
{
    public async Task<IReadOnlyList<ShiftAssignment>> GetScheduleWithDetailsAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int? positionId = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.ShiftAssignments
            .AsNoTracking()
            .Include(sa => sa.Employee)
            .Include(sa => sa.ShiftType)
            .AsQueryable();

        if (startDate.HasValue)
            query = query.Where(sa => sa.Date >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(sa => sa.Date <= endDate.Value);

        if (positionId.HasValue)
            query = query.Where(sa => sa.ShiftType != null && sa.ShiftType.PositionId == positionId.Value);

        return await query
            .OrderBy(sa => sa.Date)
            .ThenBy(sa => sa.ShiftTypeId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ShiftAssignment>> GetInDateRangeAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? employeeId = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.ShiftAssignments
            .AsNoTracking()
            .Where(sa => sa.Date >= startDate && sa.Date <= endDate);

        if (employeeId.HasValue)
            query = query.Where(sa => sa.EmployeeId == employeeId.Value);

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<List<ShiftAssignment>> GetTrackedInDateRangeAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.ShiftAssignments
            .Where(sa => sa.Date >= startDate && sa.Date <= endDate);

        if (positionId.HasValue)
        {
            query = query
                .Include(sa => sa.ShiftType)
                .Where(sa => sa.ShiftType != null && sa.ShiftType.PositionId == positionId.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public Task<ShiftAssignment?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.ShiftAssignments.FirstOrDefaultAsync(sa => sa.Id == id, cancellationToken);

    public Task<ShiftAssignment?> GetVacancyAsync(
        DateOnly date,
        int shiftTypeId,
        CancellationToken cancellationToken = default) =>
        context.ShiftAssignments
            .OrderBy(sa => sa.Id)
            .FirstOrDefaultAsync(
                sa => sa.Date == date && sa.ShiftTypeId == shiftTypeId && sa.EmployeeId == null,
                cancellationToken);

    public Task<int> CountInSlotAsync(
        DateOnly date,
        int shiftTypeId,
        int excludeId,
        CancellationToken cancellationToken = default) =>
        context.ShiftAssignments.CountAsync(
            sa => sa.Date == date && sa.ShiftTypeId == shiftTypeId && sa.Id != excludeId,
            cancellationToken);

    public async Task<bool> AnyForEmployeeAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await context.ShiftAssignments.AnyAsync(sa => sa.EmployeeId == employeeId, cancellationToken) ||
        await context.PublishedShifts.AnyAsync(s => s.EmployeeId == employeeId, cancellationToken);

    public async Task<bool> AnyForShiftTypeAsync(int shiftTypeId, CancellationToken cancellationToken = default) =>
        await context.ShiftAssignments.AnyAsync(sa => sa.ShiftTypeId == shiftTypeId, cancellationToken) ||
        await context.PublishedShifts.AnyAsync(s => s.ShiftTypeId == shiftTypeId, cancellationToken);

    public Task<int> CountForEmployeeInRangeAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default)
    {
        return context.ShiftAssignments.CountAsync(
            sa => sa.EmployeeId == employeeId && sa.Date >= startDate && sa.Date <= endDate,
            cancellationToken);
    }

    public void Add(ShiftAssignment assignment) => context.ShiftAssignments.Add(assignment);

    public void AddRange(IEnumerable<ShiftAssignment> assignments) => context.ShiftAssignments.AddRange(assignments);

    public void Remove(ShiftAssignment assignment) => context.ShiftAssignments.Remove(assignment);

    public void RemoveRange(IEnumerable<ShiftAssignment> assignments) => context.ShiftAssignments.RemoveRange(assignments);
}
