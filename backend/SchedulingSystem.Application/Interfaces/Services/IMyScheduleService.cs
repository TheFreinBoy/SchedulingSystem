using SchedulingSystem.Application.DTOs.Schedule;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface IMyScheduleService
{
    /// <summary>Графік поточного працівника від початку цього тижня до останнього опублікованого дня.</summary>
    Task<MyScheduleDto> GetOwnAsync(CancellationToken cancellationToken = default);
}
