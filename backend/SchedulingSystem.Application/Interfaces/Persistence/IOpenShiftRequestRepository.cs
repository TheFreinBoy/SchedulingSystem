using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

public interface IOpenShiftRequestRepository
{
    /// <summary>Запит для зміни, разом із працівником і типом зміни.</summary>
    Task<OpenShiftRequest?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Запити працівника в будь-якому стані.</summary>
    Task<IReadOnlyList<OpenShiftRequest>> GetForEmployeeAsync(
        int employeeId,
        DateOnly fromDate,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OpenShiftRequest>> GetPendingAsync(DateOnly fromDate, CancellationToken cancellationToken = default);

    /// <summary>Нерозглянуті запити на зміну у вказаний день, для зміни.</summary>
    Task<List<OpenShiftRequest>> GetTrackedPendingAsync(
        DateOnly date,
        int shiftTypeId,
        CancellationToken cancellationToken = default);

    void Add(OpenShiftRequest request);
    void Remove(OpenShiftRequest request);
}
