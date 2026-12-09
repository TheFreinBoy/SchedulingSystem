namespace SchedulingSystem.Application.DTOs.Positions;

public record PositionDto(
    int Id,
    string Name,
    int EmployeesCount,
    int ShiftTypesCount);

public record UpsertPositionRequest(string Name);
