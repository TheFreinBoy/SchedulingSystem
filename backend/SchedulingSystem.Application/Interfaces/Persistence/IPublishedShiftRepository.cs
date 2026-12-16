using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

public interface IPublishedShiftRepository
{
    Task<IReadOnlyList<PublishedShift>> GetWithDetailsAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int? positionId = null,
        CancellationToken cancellationToken = default);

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
