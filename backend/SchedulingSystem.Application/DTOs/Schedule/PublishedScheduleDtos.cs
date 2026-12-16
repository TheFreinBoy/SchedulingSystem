namespace SchedulingSystem.Application.DTOs.Schedule;

public record PublishedShiftDto(
    int Id,
    DateOnly Date,
    int? EmployeeId,
    string EmployeeFullName,
    int ShiftTypeId,
    string ShiftTypeName,
    string ShiftTypeShortCode,
    int PositionId,
    string PositionName,
    TimeOnly StartTime,
    TimeOnly EndTime);

public record PublishScheduleRequest(DateOnly StartDate, DateOnly EndDate, int? PositionId);

/// <summary>Дні, у які чернетка графіка відрізняється від опублікованої версії.</summary>
public record PublicationStatusDto(int ChangedDaysCount, DateOnly? FirstChangedDate, DateOnly? LastChangedDate);
