namespace SchedulingSystem.Domain.Constants;

/// <summary>Стан відсутності. На графік впливають лише схвалені записи.</summary>
public static class AbsenceStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}
