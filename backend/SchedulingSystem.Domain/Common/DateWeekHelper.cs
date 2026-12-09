namespace SchedulingSystem.Domain.Common;

public static class DateWeekHelper
{
    public static (DateOnly WeekStart, DateOnly WeekEnd) GetWeekBounds(DateOnly targetDate)
    {
        int diffToMonday = (7 + (targetDate.DayOfWeek - DayOfWeek.Monday)) % 7;
        var start = targetDate.AddDays(-diffToMonday);
        return (start, start.AddDays(6));
    }
}
