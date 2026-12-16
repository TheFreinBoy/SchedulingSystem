using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

public interface IEmployeeRepository
{
    Task<IReadOnlyList<Employee>> GetAllWithWeekAssignmentsAsync(
        DateOnly weekStart,
        DateOnly weekEnd,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Employee>> GetAllWithAvailabilitiesAsync(CancellationToken cancellationToken = default);
    Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Employee?> GetByIdWithAvailabilitiesAsync(int id, CancellationToken cancellationToken = default);
    /// <summary>Активні працівники вказаних посад: ідентифікатор працівника → посада.</summary>
    Task<IReadOnlyDictionary<int, int>> GetActiveByPositionsAsync(
        IReadOnlyCollection<int> positionIds,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, int? excludeId = null, CancellationToken cancellationToken = default);
    void Add(Employee employee);
    void Remove(Employee employee);
}
