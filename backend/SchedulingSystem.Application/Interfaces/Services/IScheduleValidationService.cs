using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface IScheduleValidationService
{
    List<RuleViolation> ValidateCandidateAssignment(
        Employee employee,
        DateOnly date,
        ShiftType targetShift,
        IReadOnlyCollection<ShiftAssignment> knownAssignments,
        int? excludeAssignmentId = null,
        bool checkForwardPatternGap = true,
        (TimeOnly Start, TimeOnly End)? fixedTime = null);

    Task<List<RuleViolation>> ValidateSingleAssignmentAsync(
        int employeeId,
        DateOnly date,
        ShiftType targetShift,
        int? excludeAssignmentId = null,
        (TimeOnly Start, TimeOnly End)? fixedTime = null,
        CancellationToken cancellationToken = default);

    Task<ScheduleAuditReportDto> AuditScheduleAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        CancellationToken cancellationToken = default);
}
