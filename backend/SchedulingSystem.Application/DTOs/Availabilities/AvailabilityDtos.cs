namespace SchedulingSystem.Application.DTOs.Availabilities;

public record EmployeeAvailabilityDto(
    int Id,
    int EmployeeId,
    string EmployeeFullName,
    string PositionName,
    DateOnly StartDate,
    DateOnly EndDate,
    int DaysCount,
    string Reason);

public record UpsertAvailabilityRequest(
    int EmployeeId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason);
