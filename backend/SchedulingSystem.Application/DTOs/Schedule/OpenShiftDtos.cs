namespace SchedulingSystem.Application.DTOs.Schedule;

/// <summary>Що працівник може зробити з відкритою зміною.</summary>
public static class OpenShiftAvailability
{
    /// <summary>Порушень немає: зміну можна взяти одразу.</summary>
    public const string Available = "Available";

    /// <summary>Перевищено норму працівника: потрібна згода адміністратора.</summary>
    public const string NeedsApproval = "NeedsApproval";

    public const string Requested = "Requested";
    public const string Rejected = "Rejected";
    public const string Unavailable = "Unavailable";
}

/// <summary>Місце на зміну. Час входить до ключа: працівник бере зміну саме на той час, який бачив.</summary>
public record ShiftSlot(DateOnly Date, int ShiftTypeId, TimeOnly StartTime, TimeOnly EndTime);

public record OpenShiftDto(
    DateOnly Date,
    int ShiftTypeId,
    string ShiftTypeName,
    TimeOnly StartTime,
    TimeOnly EndTime,
    double Hours,
    int VacantCount,
    string Availability,
    IReadOnlyList<string> Reasons,
    int? RequestId,
    string? ReviewComment);

/// <summary>Запит очима адміністратора. Причини й можливість схвалення рахуються за поточним станом графіка.</summary>
public record OpenShiftRequestDto(
    int Id,
    string EmployeeFullName,
    string PositionName,
    DateOnly Date,
    string ShiftTypeName,
    TimeOnly StartTime,
    TimeOnly EndTime,
    double Hours,
    bool CanApprove,
    IReadOnlyList<string> Reasons);

public record ReviewOpenShiftRequest(bool Approve, string? Comment = null);
