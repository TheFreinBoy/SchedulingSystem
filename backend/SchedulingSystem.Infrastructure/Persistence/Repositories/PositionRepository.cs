using Microsoft.EntityFrameworkCore;
using SchedulingSystem.Application.DTOs.Positions;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Repositories;

public class PositionRepository(ApplicationDbContext context) : IPositionRepository
{
    public async Task<IReadOnlyList<PositionDto>> GetAllWithCountsAsync(CancellationToken cancellationToken = default)
    {
        return await context.Positions
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .Select(p => new PositionDto(
                p.Id,
                p.Name,
                p.Employees.Count,
                p.ShiftTypes.Count))
            .ToListAsync(cancellationToken);
    }

    public Task<Position?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.Positions.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<(int EmployeesCount, int ShiftTypesCount)> GetRelatedCountsAsync(
        int positionId,
        CancellationToken cancellationToken = default)
    {
        var employeesCount = await context.Employees.CountAsync(e => e.PositionId == positionId, cancellationToken);
        var shiftTypesCount = await context.ShiftTypes.CountAsync(st => st.PositionId == positionId, cancellationToken);
        return (employeesCount, shiftTypesCount);
    }

    public Task<bool> ExistsByNameAsync(
        string name,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = name.ToLower();
        return context.Positions.AnyAsync(
            p => (!excludeId.HasValue || p.Id != excludeId.Value) && p.Name.ToLower() == normalized,
            cancellationToken);
    }

    public Task<bool> HasEmployeesAsync(int positionId, CancellationToken cancellationToken = default) =>
        context.Employees.AnyAsync(e => e.PositionId == positionId, cancellationToken);

    public Task<bool> HasShiftTypesAsync(int positionId, CancellationToken cancellationToken = default) =>
        context.ShiftTypes.AnyAsync(st => st.PositionId == positionId, cancellationToken);

    public void Add(Position position) => context.Positions.Add(position);

    public void Remove(Position position) => context.Positions.Remove(position);
}
