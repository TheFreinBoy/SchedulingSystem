using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Schedule;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface ISchedulePublicationService
{
    Task<IReadOnlyList<PublishedShiftDto>> GetPublishedAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int? positionId = null,
        CancellationToken cancellationToken = default);

    Task<PublicationStatusDto> GetStatusAsync(int? positionId = null, CancellationToken cancellationToken = default);

    /// <summary>Замінює опубліковану версію за період поточною чернеткою.</summary>
    Task<ActionMessageResponse> PublishAsync(
        PublishScheduleRequest request,
        CancellationToken cancellationToken = default);
}
