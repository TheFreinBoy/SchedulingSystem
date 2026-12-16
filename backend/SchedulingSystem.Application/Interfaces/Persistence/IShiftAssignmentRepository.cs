using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

public interface IShiftAssignmentRepository
{
    Task<IReadOnlyList<ShiftAssignment>> GetScheduleWithDetailsAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int? positionId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ShiftAssignment>> GetInDateRangeAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? employeeId = null,
        CancellationToken cancellationToken = default);

    Task<List<ShiftAssignment>> GetTrackedInDateRangeAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        CancellationToken cancellationToken = default);

    Task<ShiftAssignment?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    /// <summary>Вакантне (без працівника) місце на зміну у вказану дату.</summary>
    Task<ShiftAssignment?> GetVacancyAsync(
        DateOnly date,
        int shiftTypeId,
        CancellationToken cancellationToken = default);

    /// <summary>Кількість зайнятих і вакантних місць на зміну, крім указаного призначення.</summary>
    Task<int> CountInSlotAsync(
        DateOnly date,
        int shiftTypeId,
        int excludeId,
        CancellationToken cancellationToken = default);

    /// <summary>Чи є в працівника зміни в чернетці або в опублікованому графіку.</summary>
    Task<bool> AnyForEmployeeAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Чи використовується тип зміни в чернетці або в опублікованому графіку.</summary>
    Task<bool> AnyForShiftTypeAsync(int shiftTypeId, CancellationToken cancellationToken = default);
    Task<int> CountForEmployeeInRangeAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default);

    void Add(ShiftAssignment assignment);
    void AddRange(IEnumerable<ShiftAssignment> assignments);
    void Remove(ShiftAssignment assignment);
    void RemoveRange(IEnumerable<ShiftAssignment> assignments);
}
