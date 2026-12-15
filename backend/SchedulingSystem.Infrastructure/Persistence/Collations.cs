namespace SchedulingSystem.Infrastructure.Persistence;

internal static class Collations
{
    /// <summary>
    /// Українське сортування ICU для імен і назв. Потрібне незалежно від локалі сервера:
    /// у локалі "C" функція lower() не змінює кирилицю, тож унікальність без регістру не працює.
    /// </summary>
    public const string Ukrainian = "uk-x-icu";
}
