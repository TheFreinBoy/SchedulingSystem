namespace SchedulingSystem.Application.Services;

/// <summary>Дати в текстах для користувача.</summary>
internal static class DateFormat
{
    public static string Period(DateOnly start, DateOnly end) =>
        start == end ? $"{start:dd.MM.yyyy}" : $"{start:dd.MM.yyyy}–{end:dd.MM.yyyy}";
}
