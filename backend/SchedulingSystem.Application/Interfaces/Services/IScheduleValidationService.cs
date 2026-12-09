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
        IReadOnlyDictionary<int, ShiftType> shiftTypesMap,
        int? excludeAssignmentId = null,
        bool checkForwardPatternGap = true);

    Task<List<RuleViolation>> ValidateSingleAssignmentAsync(
        int employeeId,
        DateOnly date,
        int shiftTypeId,
        int? excludeAssignmentId = null,
        CancellationToken cancellationToken = default);

    Task<ScheduleAuditReportDto> AuditScheduleAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        CancellationToken cancellationToken = default);
}
