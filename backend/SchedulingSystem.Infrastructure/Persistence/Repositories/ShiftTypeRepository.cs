using Microsoft.EntityFrameworkCore;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Repositories;

public class ShiftTypeRepository(ApplicationDbContext context) : IShiftTypeRepository
{
    public async Task<IReadOnlyList<ShiftType>> GetAllWithPositionAsync(CancellationToken cancellationToken = default)
    {
        return await context.ShiftTypes
            .AsNoTracking()
            .Include(st => st.Position)
            .OrderBy(st => st.PositionId)
            .ThenBy(st => st.StartTime)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ShiftType>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await context.ShiftTypes
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public Task<ShiftType?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.ShiftTypes.FirstOrDefaultAsync(st => st.Id == id, cancellationToken);

    public Task<bool> ExistsByShortCodeAsync(
        int positionId,
        string shortCode,
        int? excludeId = null,
        CancellationToken cancellationToken = default) =>
        context.ShiftTypes.AnyAsync(
            st => (!excludeId.HasValue || st.Id != excludeId.Value) &&
                  st.PositionId == positionId &&
                  st.ShortCode == shortCode,
            cancellationToken);

    public void Add(ShiftType shiftType) => context.ShiftTypes.Add(shiftType);

    public void Remove(ShiftType shiftType) => context.ShiftTypes.Remove(shiftType);
}
