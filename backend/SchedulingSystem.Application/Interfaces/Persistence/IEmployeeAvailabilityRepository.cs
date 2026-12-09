using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

public interface IEmployeeAvailabilityRepository
{
    Task<IReadOnlyList<EmployeeAvailability>> GetAllWithDetailsAsync(
        int? employeeId = null,
        CancellationToken cancellationToken = default);

    Task<EmployeeAvailability?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> HasOverlapAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate,
        int? excludeId = null,
        CancellationToken cancellationToken = default);

    void Add(EmployeeAvailability availability);
    void Remove(EmployeeAvailability availability);
}
