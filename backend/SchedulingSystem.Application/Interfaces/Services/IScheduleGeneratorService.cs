namespace SchedulingSystem.Application.Interfaces.Services;

public interface IScheduleGeneratorService
{
    Task<int> GenerateScheduleAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        CancellationToken cancellationToken = default);
}
