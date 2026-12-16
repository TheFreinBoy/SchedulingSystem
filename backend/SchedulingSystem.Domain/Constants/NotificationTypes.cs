namespace SchedulingSystem.Domain.Constants;

public static class NotificationTypes
{
    public const string SchedulePublished = "SchedulePublished";

    /// <summary>Для адміністратора: працівник надіслав, змінив або відкликав запит.</summary>
    public const string AbsenceRequest = "AbsenceRequest";

    /// <summary>Для працівника: рішення щодо запиту або зміна його відсутності адміністратором.</summary>
    public const string AbsenceDecision = "AbsenceDecision";
}
