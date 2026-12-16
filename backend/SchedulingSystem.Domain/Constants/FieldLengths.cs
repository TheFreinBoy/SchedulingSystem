namespace SchedulingSystem.Domain.Constants;

/// <summary>Максимальні довжини текстових полів: спільні для валідації в сервісах і схеми бази даних.</summary>
public static class FieldLengths
{
    public const int PersonName = 100;
    public const int Email = 254;
    public const int PasswordHash = 255;
    public const int Role = 20;
    public const int PositionName = 100;
    public const int ShiftTypeName = 100;
    public const int ShiftTypeShortCode = 10;
    public const int AssignmentStatus = 20;
    public const int AbsenceTypeName = 100;
    public const int AbsenceComment = 500;
    public const int AbsenceStatus = 20;
    public const int NotificationType = 30;
    public const int NotificationMessage = 1200;
    public const int StaffingExceptionComment = 200;
}
