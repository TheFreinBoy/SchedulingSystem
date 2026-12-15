namespace SchedulingSystem.Application.DTOs.Schedule;

public record ShiftAssignmentDto(
    int Id,
    DateOnly Date,
    int? EmployeeId,
    string EmployeeFullName,
    int ShiftTypeId,
    string ShiftTypeName,
    string ShiftTypeShortCode,
    string Status,
    TimeOnly StartTime,
    TimeOnly EndTime);

public record UpsertShiftAssignmentRequest(
    DateOnly Date,
    int? EmployeeId,
    int ShiftTypeId);

/// <param name="Rebuild">
/// true: звільнити згенеровані зміни, що порушують правила або норму, і знайти їм заміну;
/// false: лише заповнити вакантні місця.
/// </param>
public record GenerateScheduleRequest(
    DateOnly StartDate,
    DateOnly EndDate,
    int? PositionId,
    bool Rebuild = false);

public record ScheduleGenerationResult(
    int AssignedCount,
    int ReleasedCount,
    int RelocatedCount,
    int VacantCount,
    int ManualConflictsCount)
{
    public static readonly ScheduleGenerationResult Empty = new(0, 0, 0, 0, 0);
}

public record RuleViolation(string Code, string Message);

public record ScheduleConflictDto(
    DateOnly Date,
    string EmployeeName,
    string ShiftName,
    string RuleType,
    string Description);

public record ScheduleAuditReportDto(
    DateOnly StartDate,
    DateOnly EndDate,
    int TotalRequiredSlots,
    int FilledSlots,
    double CoveragePercent,
    double AverageWorkloadPercent,
    int ViolationsCount,
    IReadOnlyList<ScheduleConflictDto> Violations);
