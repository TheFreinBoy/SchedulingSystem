namespace SchedulingSystem.Domain.Common;

/// <summary>Розрахунки часу зміни з урахуванням переходу через північ.</summary>
public static class ShiftTimeHelper
{
    // Віднімання TimeOnly виконується по колу доби, тому нічні зміни рахуються коректно.
    public static double GetDurationHours(TimeOnly start, TimeOnly end) => (end - start).TotalHours;

    public static (DateTime Start, DateTime End) GetWindow(DateOnly date, TimeOnly start, TimeOnly end)
    {
        var windowStart = date.ToDateTime(start);
        return (windowStart, windowStart.AddHours(GetDurationHours(start, end)));
    }
}
