namespace SchedulingSystem.Domain.Constants;

public static class NotificationTypes
{
    public const string SchedulePublished = "SchedulePublished";

    /// <summary>Для адміністратора: працівник надіслав, змінив або відкликав запит.</summary>
    public const string AbsenceRequest = "AbsenceRequest";

    /// <summary>Для працівника: рішення щодо запиту або зміна його відсутності адміністратором.</summary>
    public const string AbsenceDecision = "AbsenceDecision";

    /// <summary>Для працівника: в опублікованому графіку з'явилися вакантні зміни його посади.</summary>
    public const string OpenShiftsPublished = "OpenShiftsPublished";

    /// <summary>Для адміністратора: працівник сам узяв вакантну зміну.</summary>
    public const string OpenShiftTaken = "OpenShiftTaken";

    /// <summary>Для адміністратора: працівник надіслав або відкликав запит на зміну понад норму.</summary>
    public const string OpenShiftRequest = "OpenShiftRequest";

    /// <summary>Для працівника: рішення щодо його запиту на відкриту зміну.</summary>
    public const string OpenShiftDecision = "OpenShiftDecision";

    public static readonly string[] All =
    [
        SchedulePublished, AbsenceRequest, AbsenceDecision,
        OpenShiftsPublished, OpenShiftTaken, OpenShiftRequest, OpenShiftDecision
    ];
}
