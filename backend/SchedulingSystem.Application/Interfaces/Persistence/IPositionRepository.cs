using SchedulingSystem.Application.DTOs.Positions;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

public interface IPositionRepository
{
    Task<IReadOnlyList<PositionDto>> GetAllWithCountsAsync(CancellationToken cancellationToken = default);
    Task<Position?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<(int EmployeesCount, int ShiftTypesCount)> GetRelatedCountsAsync(int positionId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> HasEmployeesAsync(int positionId, CancellationToken cancellationToken = default);
    Task<bool> HasShiftTypesAsync(int positionId, CancellationToken cancellationToken = default);
    void Add(Position position);
    void Remove(Position position);
}
