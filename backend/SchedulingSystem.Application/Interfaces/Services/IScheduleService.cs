using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Schedule;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface IScheduleService
{
    Task<IReadOnlyList<ShiftAssignmentDto>> GetScheduleAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int? positionId = null,
        CancellationToken cancellationToken = default);

    Task<ScheduleAuditReportDto> ValidateScheduleAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        CancellationToken cancellationToken = default);

    Task<ActionMessageResponse> AssignShiftAsync(
        UpsertShiftAssignmentRequest request,
        CancellationToken cancellationToken = default);

    Task<ActionMessageResponse> UpdateAssignmentAsync(
        int id,
        UpsertShiftAssignmentRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAssignmentAsync(int id, CancellationToken cancellationToken = default);

    Task<ActionMessageResponse> DeleteRangeAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        bool includeManual = false,
        CancellationToken cancellationToken = default);

    Task<ActionMessageResponse> GenerateScheduleAsync(
        GenerateScheduleRequest request,
        CancellationToken cancellationToken = default);
}
