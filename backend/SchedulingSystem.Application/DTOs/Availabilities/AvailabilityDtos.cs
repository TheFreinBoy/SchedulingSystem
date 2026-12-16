namespace SchedulingSystem.Application.DTOs.Availabilities;

public record EmployeeAvailabilityDto(
    int Id,
    int EmployeeId,
    string EmployeeFullName,
    string PositionName,
    DateOnly StartDate,
    DateOnly EndDate,
    int DaysCount,
    int AbsenceTypeId,
    string AbsenceTypeName,
    string? Comment,
    string Status,
    string? ReviewComment,
    DateTime UpdatedAt);

public record UpsertAvailabilityRequest(
    int EmployeeId,
    DateOnly StartDate,
    DateOnly EndDate,
    int AbsenceTypeId,
    string? Comment = null);

/// <summary>UpdatedAt підтверджує, що рішення стосується саме тієї версії запиту, яку бачив адміністратор.</summary>
public record ReviewAvailabilityRequest(bool Approve, DateTime UpdatedAt, string? Comment = null);

/// <summary>Що зачепить відсутність: зміни працівника в чернетці та вже відсутні колеги з тієї ж посади.</summary>
public record AbsenceImpactDto(
    IReadOnlyList<AffectedShiftDto> Shifts,
    IReadOnlyList<AbsentColleagueDto> AbsentColleagues);

public record AffectedShiftDto(DateOnly Date, TimeOnly StartTime, TimeOnly EndTime);

public record AbsentColleagueDto(string FullName, DateOnly StartDate, DateOnly EndDate);

public record AbsenceTypeDto(int Id, string Name);
