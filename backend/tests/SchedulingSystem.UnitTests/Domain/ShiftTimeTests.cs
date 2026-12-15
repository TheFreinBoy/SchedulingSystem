using SchedulingSystem.Domain.Common;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.UnitTests.Support;

namespace SchedulingSystem.UnitTests.Domain;

public class ShiftTimeTests
{
    [Theory]
    [InlineData("08:00", "16:00", 8)]
    [InlineData("22:00", "06:00", 8)]
    [InlineData("16:00", "00:00", 8)]
    [InlineData("00:00", "12:00", 12)]
    [InlineData("09:00", "17:30", 8.5)]
    public void Duration_handles_day_and_night_shifts(string start, string end, double expectedHours)
    {
        Assert.Equal(expectedHours, ShiftTimeHelper.GetDurationHours(TimeOnly.Parse(start), TimeOnly.Parse(end)));
    }

    [Fact]
    public void Night_shift_window_ends_on_the_next_day()
    {
        var (start, end) = ShiftTimeHelper.GetWindow(new DateOnly(2027, 12, 31), new TimeOnly(22, 0), new TimeOnly(6, 0));

        Assert.Equal(new DateTime(2027, 12, 31, 22, 0, 0), start);
        Assert.Equal(new DateTime(2028, 1, 1, 6, 0, 0), end);
    }

    [Fact]
    public void Assignment_keeps_its_time_when_the_shift_type_changes()
    {
        var shiftType = Build.ShiftType(1, "08:00", "16:00");
        var assignment = Build.Assignment(Build.Monday, shiftType, employeeId: 1, ShiftAssignmentStatuses.Manual);

        shiftType.StartTime = new TimeOnly(9, 0);
        shiftType.EndTime = new TimeOnly(21, 0);

        Assert.Equal(8, assignment.GetDurationHours());
        Assert.Equal(new TimeOnly(8, 0), assignment.StartTime);
    }

    [Theory]
    [InlineData("2027-03-01", "2027-03-01", "2027-03-07")] // понеділок
    [InlineData("2027-03-07", "2027-03-01", "2027-03-07")] // неділя
    [InlineData("2027-01-01", "2026-12-28", "2027-01-03")] // тиждень на межі років
    public void Week_runs_from_monday_to_sunday(string date, string expectedStart, string expectedEnd)
    {
        var (start, end) = DateWeekHelper.GetWeekBounds(DateOnly.Parse(date));

        Assert.Equal(DateOnly.Parse(expectedStart), start);
        Assert.Equal(DateOnly.Parse(expectedEnd), end);
    }
}
