namespace SchedulingSystem.Domain.Constants;

/// <summary>Стан запиту працівника. На графік впливають лише схвалені.</summary>
public static class RequestStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}
