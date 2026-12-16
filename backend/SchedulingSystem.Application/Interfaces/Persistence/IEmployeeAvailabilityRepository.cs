using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

public interface IEmployeeAvailabilityRepository
{
    Task<IReadOnlyList<EmployeeAvailability>> GetAllWithDetailsAsync(
        int? employeeId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Запис для зміни, разом із працівником і причиною.</summary>
    Task<EmployeeAvailability?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Схвалені відсутності інших працівників тієї ж посади, що перетинаються з періодом.</summary>
    Task<IReadOnlyList<EmployeeAvailability>> GetApprovedForColleaguesAsync(
        Employee employee,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default);

    /// <summary>Відхилені запити не враховуються: ці дати можна запросити знову.</summary>
    Task<bool> HasOverlapAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate,
        int? excludeId = null,
        CancellationToken cancellationToken = default);

    void Add(EmployeeAvailability availability);
    void Remove(EmployeeAvailability availability);
}
