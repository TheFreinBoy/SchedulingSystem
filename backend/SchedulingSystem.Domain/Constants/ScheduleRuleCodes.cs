namespace SchedulingSystem.Domain.Constants;

public static class ScheduleRuleCodes
{
    public const string Inactive = "INACTIVE";
    public const string PositionMismatch = "POSITION_MISMATCH";
    public const string Unavailable = "UNAVAILABLE";
    public const string DoubleBooking = "DOUBLE_BOOKING";
    public const string RestViolation = "REST_VIOLATION";
    public const string PatternWorkLimit = "PATTERN_WORK_LIMIT";
    public const string PatternOffLimit = "PATTERN_OFF_LIMIT";
    public const string WeeklyOvertime = "WEEKLY_OVERTIME";
    public const string Understaffed = "UNDERSTAFFED";
}
