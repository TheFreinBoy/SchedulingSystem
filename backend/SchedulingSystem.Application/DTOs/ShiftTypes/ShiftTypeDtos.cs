namespace SchedulingSystem.Application.DTOs.ShiftTypes;

public record ShiftTypeDto(
    int Id,
    string Name,
    string ShortCode,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int RequiredStaffCount,
    int PositionId,
    string PositionName);

public record UpsertShiftTypeRequest(
    string Name,
    string ShortCode,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int RequiredStaffCount,
    int PositionId);
