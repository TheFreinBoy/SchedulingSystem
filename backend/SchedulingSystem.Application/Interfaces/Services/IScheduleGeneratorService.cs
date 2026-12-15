using SchedulingSystem.Application.DTOs.Schedule;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface IScheduleGeneratorService
{
    Task<ScheduleGenerationResult> GenerateScheduleAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        bool rebuild = false,
        CancellationToken cancellationToken = default);
}
