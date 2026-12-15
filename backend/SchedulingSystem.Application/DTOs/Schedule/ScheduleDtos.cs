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

public record GenerateScheduleRequest(
    DateOnly StartDate,
    DateOnly EndDate,
    int? PositionId);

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
