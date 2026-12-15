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
    string? Comment);

public record UpsertAvailabilityRequest(
    int EmployeeId,
    DateOnly StartDate,
    DateOnly EndDate,
    int AbsenceTypeId,
    string? Comment = null);

public record AbsenceTypeDto(int Id, string Name);
