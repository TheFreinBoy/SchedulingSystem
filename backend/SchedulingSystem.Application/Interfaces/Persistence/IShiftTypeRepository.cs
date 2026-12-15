using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

public interface IShiftTypeRepository
{
    Task<IReadOnlyList<ShiftType>> GetAllWithPositionAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ShiftType>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ShiftType?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByShortCodeAsync(
        int positionId,
        string shortCode,
        int? excludeId = null,
        CancellationToken cancellationToken = default);
    void Add(ShiftType shiftType);
    void Remove(ShiftType shiftType);
}
