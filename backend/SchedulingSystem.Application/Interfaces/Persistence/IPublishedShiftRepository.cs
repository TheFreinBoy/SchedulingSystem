using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

public interface IPublishedShiftRepository
{
    Task<IReadOnlyList<PublishedShift>> GetWithDetailsAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int? positionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Зміни працівника від указаної дати, упорядковані за часом.</summary>
    Task<IReadOnlyList<PublishedShift>> GetForEmployeeAsync(
        int employeeId,
        DateOnly fromDate,
        CancellationToken cancellationToken = default);

    /// <summary>Вакантні місця посади від указаної дати, разом із типом зміни.</summary>
    Task<IReadOnlyList<PublishedShift>> GetVacanciesAsync(
        int positionId,
        DateOnly fromDate,
        CancellationToken cancellationToken = default);

    /// <summary>Останній день, на який опубліковано графік посади.</summary>
    Task<DateOnly?> GetLastDateAsync(int positionId, CancellationToken cancellationToken = default);

    Task<List<PublishedShift>> GetTrackedInDateRangeAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Дати, у які чернетка та опублікована версія не збігаються.</summary>
    Task<IReadOnlyList<DateOnly>> GetChangedDatesAsync(
        int? positionId = null,
        CancellationToken cancellationToken = default);

    void AddRange(IEnumerable<PublishedShift> shifts);
    void RemoveRange(IEnumerable<PublishedShift> shifts);
}
