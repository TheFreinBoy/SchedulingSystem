namespace SchedulingSystem.Application.DTOs.ShiftTypes;

public record ShiftTypeDto(
    int Id,
    string Name,
    string ShortCode,
    TimeSpan StartTime,
    TimeSpan EndTime,
    int RequiredStaffCount,
    int PositionId,
    string PositionName);

public record UpsertShiftTypeRequest(
    string Name,
    string ShortCode,
    TimeSpan StartTime,
    TimeSpan EndTime,
    int RequiredStaffCount,
    int PositionId);
