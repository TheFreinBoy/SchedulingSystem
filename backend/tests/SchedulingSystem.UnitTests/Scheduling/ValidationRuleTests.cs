using SchedulingSystem.Application.Services;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.UnitTests.Support;

namespace SchedulingSystem.UnitTests.Scheduling;

/// <summary>Кожне правило перевіряється з обох боків межі: порушення є і порушення немає.</summary>
public class ValidationRuleTests
{
    private static readonly DateOnly Day = Build.Monday;
    private readonly ShiftType _day = Build.ShiftType(1, "08:00", "16:00");
    private readonly Employee _employee = Build.Employee(1);

    private List<string> Codes(
        DateOnly date,
        ShiftType shiftType,
        IEnumerable<ShiftAssignment>? known = null,
        int? excludeId = null,
        bool checkForward = true)
    {
        var store = new InMemorySchedule();
        return new ScheduleValidationService(store, store, store)
            .ValidateCandidateAssignment(_employee, date, shiftType, (known ?? []).ToList(), excludeId, checkForward)
            .Select(v => v.Code)
            .ToList();
    }

    private IEnumerable<ShiftAssignment> Worked(params int[] dayOffsets) =>
        dayOffsets.Select(offset => Build.Assignment(Day.AddDays(offset), _day, _employee.Id));

    [Fact]
    public void Suitable_employee_has_no_violations() => Assert.Empty(Codes(Day, _day));

    [Fact]
    public void Archived_employee_is_rejected()
    {
        _employee.IsActive = false;
        Assert.Equal([ScheduleRuleCodes.Inactive], Codes(Day, _day));
    }

    [Fact]
    public void Other_position_is_rejected() =>
        Assert.Equal([ScheduleRuleCodes.PositionMismatch], Codes(Day, Build.ShiftType(2, positionId: 99)));

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void Absence_includes_both_boundary_dates(int offset, bool violated)
    {
        Build.Absence(_employee, Day, Day.AddDays(2));
        Assert.Equal(violated, Codes(Day.AddDays(offset), _day).Contains(ScheduleRuleCodes.Unavailable));
    }

    [Theory]
    [InlineData(RequestStatuses.Pending)]
    [InlineData(RequestStatuses.Rejected)]
    public void Absence_without_approval_does_not_block_work(string status)
    {
        Build.Absence(_employee, Day, Day, status);
        Assert.Empty(Codes(Day, _day));
    }

    [Fact]
    public void Second_shift_on_the_same_day_is_rejected() =>
        Assert.Contains(ScheduleRuleCodes.DoubleBooking, Codes(Day, _day, Worked(0)));

    [Fact]
    public void Edited_assignment_does_not_conflict_with_itself()
    {
        var existing = Worked(0).ToList();
        Assert.Empty(Codes(Day, _day, existing, excludeId: existing[0].Id));
    }

    [Theory]
    [InlineData("12:00", "20:00", false)] // рівно 12 годин до 08:00
    [InlineData("12:30", "20:30", true)] // 11,5 години
    [InlineData("22:00", "06:00", true)] // нічна закінчується того ж ранку
    public void Rest_after_the_previous_shift_must_be_at_least_12_hours(string start, string end, bool violated)
    {
        var previous = Build.Assignment(Day.AddDays(-1), Build.ShiftType(2, start, end), _employee.Id);
        Assert.Equal(violated, Codes(Day, _day, [previous]).Contains(ScheduleRuleCodes.RestViolation));
    }

    [Theory]
    [InlineData("04:00", "12:00", false)] // рівно 12 годин після 16:00
    [InlineData("03:30", "11:30", true)]
    public void Rest_before_the_next_shift_must_be_at_least_12_hours(string start, string end, bool violated)
    {
        var next = Build.Assignment(Day.AddDays(1), Build.ShiftType(2, start, end), _employee.Id);
        Assert.Equal(violated, Codes(Day, _day, [next]).Contains(ScheduleRuleCodes.RestViolation));
    }

    [Fact]
    public void Rest_is_measured_by_the_time_stored_in_the_assignment()
    {
        var evening = Build.ShiftType(2, "16:00", "00:00");
        var previous = Build.Assignment(Day.AddDays(-1), evening, _employee.Id);
        evening.StartTime = new TimeOnly(6, 0);
        evening.EndTime = new TimeOnly(14, 0);

        Assert.Contains(ScheduleRuleCodes.RestViolation, Codes(Day, _day, [previous]));
    }

    [Fact]
    public void Fifth_working_day_in_a_row_is_allowed_for_5_2() =>
        Assert.Empty(Codes(Day.AddDays(4), _day, Worked(0, 1, 2, 3)));

    [Fact]
    public void Sixth_working_day_in_a_row_is_rejected_for_5_2() =>
        Assert.Contains(ScheduleRuleCodes.PatternWorkLimit, Codes(Day.AddDays(5), _day, Worked(0, 1, 2, 3, 4)));

    [Fact]
    public void Joining_two_blocks_counts_both_sides() =>
        Assert.Contains(ScheduleRuleCodes.PatternWorkLimit, Codes(Day.AddDays(3), _day, Worked(0, 1, 2, 4, 5)));

    [Theory]
    [InlineData(6, true)] // лише один вихідний
    [InlineData(7, false)] // два вихідні
    public void Full_block_must_be_followed_by_all_days_off(int offset, bool violated) =>
        Assert.Equal(
            violated,
            Codes(Day.AddDays(offset), _day, Worked(0, 1, 2, 3, 4)).Contains(ScheduleRuleCodes.PatternOffLimit));

    [Fact]
    public void Completing_a_block_too_close_to_the_next_shift_is_rejected_only_with_forward_check()
    {
        var known = Worked(0, 1, 2, 3, 6).ToList();

        Assert.Contains(ScheduleRuleCodes.PatternOffLimit, Codes(Day.AddDays(4), _day, known));
        Assert.DoesNotContain(ScheduleRuleCodes.PatternOffLimit, Codes(Day.AddDays(4), _day, known, checkForward: false));
    }

    [Theory]
    [InlineData(40, false)]
    [InlineData(39, true)]
    public void Weekly_hours_may_reach_but_not_exceed_the_limit(int maxHours, bool violated)
    {
        _employee.MaxHoursPerWeek = maxHours;
        Assert.Equal(
            violated,
            Codes(Day.AddDays(4), _day, Worked(0, 1, 2, 3)).Contains(ScheduleRuleCodes.WeeklyOvertime));
    }

    [Fact]
    public void Hours_of_the_previous_week_are_not_counted()
    {
        _employee.MaxHoursPerWeek = 8;
        Assert.DoesNotContain(ScheduleRuleCodes.WeeklyOvertime, Codes(Day, _day, Worked(-1)));
    }
}
