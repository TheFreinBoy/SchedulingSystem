namespace SchedulingSystem.Application.DTOs.Employees;

public record EmployeeDto(
    int Id,
    string FirstName,
    string LastName,
    string? MiddleName,
    string Email,
    double CurrentWeekHours,
    int MaxHoursPerWeek,
    int PositionId,
    string PositionName,
    int WorkDaysPattern,
    int OffDaysPattern,
    bool IsActive,
    string AccountStatus);

public record CreateEmployeeRequest(
    string FirstName,
    string LastName,
    string? MiddleName,
    string Email,
    int MaxHoursPerWeek,
    int PositionId,
    int WorkDaysPattern = 5,
    int OffDaysPattern = 2);

public record UpdateEmployeeRequest(
    string FirstName,
    string LastName,
    string? MiddleName,
    string Email,
    int MaxHoursPerWeek,
    int PositionId,
    int WorkDaysPattern,
    int OffDaysPattern,
    bool IsActive = true);
