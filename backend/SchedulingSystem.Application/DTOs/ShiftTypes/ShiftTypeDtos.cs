namespace SchedulingSystem.Application.DTOs.ShiftTypes;

/// <param name="WeekdayStaffCounts">Норма персоналу за днями тижня: 7 значень, від понеділка до неділі.</param>
public record ShiftTypeDto(
    int Id,
    string Name,
    string ShortCode,
    TimeOnly StartTime,
    TimeOnly EndTime,
    IReadOnlyList<int> WeekdayStaffCounts,
    IReadOnlyList<StaffingExceptionDto> StaffingExceptions,
    int PositionId,
    string PositionName);

/// <param name="WeekdayStaffCounts">Норма персоналу за днями тижня: 7 значень, від понеділка до неділі.</param>
public record UpsertShiftTypeRequest(
    string Name,
    string ShortCode,
    TimeOnly StartTime,
    TimeOnly EndTime,
    IReadOnlyList<int> WeekdayStaffCounts,
    int PositionId,
    IReadOnlyList<StaffingExceptionDto>? StaffingExceptions = null);

public record StaffingExceptionDto(DateOnly Date, int RequiredStaffCount, string? Comment = null);
