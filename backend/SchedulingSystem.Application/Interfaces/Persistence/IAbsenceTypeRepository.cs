using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

public interface IAbsenceTypeRepository
{
    Task<IReadOnlyList<AbsenceType>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<AbsenceType?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
