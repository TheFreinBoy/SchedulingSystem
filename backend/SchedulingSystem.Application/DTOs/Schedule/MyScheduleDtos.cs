namespace SchedulingSystem.Application.DTOs.Schedule;

/// <summary>
/// Опубліковані зміни поточного працівника. NextShift може бути зміною, яка вже триває.
/// NextDaysOff дорівнює null, якщо в опублікованому графіку вихідних попереду немає.
/// </summary>
public record MyScheduleDto(
    DateOnly Today,
    int MaxHoursPerWeek,
    DateOnly? PublishedUntil,
    MyShiftDto? NextShift,
    DaysOffDto? NextDaysOff,
    IReadOnlyList<MyWeekDto> Weeks);

public record MyWeekDto(DateOnly StartDate, DateOnly EndDate, double Hours, IReadOnlyList<MyShiftDto> Shifts);

public record MyShiftDto(
    int Id,
    DateOnly Date,
    string ShiftTypeName,
    string ShiftTypeShortCode,
    TimeOnly StartTime,
    TimeOnly EndTime,
    double Hours,
    bool IsInProgress,
    bool IsFinished);

public record DaysOffDto(DateOnly StartDate, DateOnly EndDate);
