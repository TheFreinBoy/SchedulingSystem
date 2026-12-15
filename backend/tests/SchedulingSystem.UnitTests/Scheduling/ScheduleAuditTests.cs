using SchedulingSystem.Domain.Constants;
using SchedulingSystem.UnitTests.Support;

namespace SchedulingSystem.UnitTests.Scheduling;

public class ScheduleAuditTests
{
    private static readonly DateOnly Monday = Build.Monday;

    [Fact]
    public async Task Coverage_is_the_share_of_filled_slots()
    {
        var store = new InMemorySchedule();
        var shift = Build.ShiftType(1, staff: 2);
        store.ShiftTypes.Add(shift);
        store.Employees.AddRange([Build.Employee(1), Build.Employee(2)]);
        store.Assignments.AddRange(
        [
            Build.Assignment(Monday, shift, 1),
            Build.Assignment(Monday, shift, 2),
            Build.Assignment(Monday.AddDays(1), shift, 1),
            Build.Assignment(Monday.AddDays(1), shift, null, ShiftAssignmentStatuses.Unassigned)
        ]);

        var report = await store.AuditAsync(Monday, Monday.AddDays(1));

        Assert.Equal(4, report.TotalRequiredSlots);
        Assert.Equal(3, report.FilledSlots);
        Assert.Equal(75, report.CoveragePercent);
        var violation = Assert.Single(report.Violations);
        Assert.Equal(ScheduleRuleCodes.Understaffed, violation.RuleType);
        Assert.Equal(Monday.AddDays(1), violation.Date);
    }

    [Fact]
    public async Task Extra_people_do_not_compensate_for_another_day()
    {
        var store = new InMemorySchedule();
        var shift = Build.ShiftType(1, staff: 1);
        store.ShiftTypes.Add(shift);
        store.Employees.AddRange([Build.Employee(1), Build.Employee(2)]);
        store.Assignments.AddRange([Build.Assignment(Monday, shift, 1), Build.Assignment(Monday, shift, 2)]);

        Assert.Equal(50, (await store.AuditAsync(Monday, Monday.AddDays(1))).CoveragePercent);
    }

    [Fact]
    public async Task Period_without_demand_is_fully_covered()
    {
        var store = new InMemorySchedule();
        store.ShiftTypes.Add(Build.ShiftType(1, staff: 2, weekendStaff: 0));

        var report = await store.AuditAsync(Monday.AddDays(5), Monday.AddDays(6));

        Assert.Equal(100, report.CoveragePercent);
        Assert.Empty(report.Violations);
    }

    [Fact]
    public async Task Weekly_overtime_is_reported_once_per_week()
    {
        var store = new InMemorySchedule();
        var shift = Build.ShiftType(1, "08:00", "20:00", staff: 0);
        store.ShiftTypes.Add(shift);
        store.Employees.Add(Build.Employee(1));
        for (int i = 0; i < 4; i++)
            store.Assignments.Add(Build.Assignment(Monday.AddDays(i), shift, 1));

        var violation = Assert.Single((await store.AuditAsync(Monday, Monday.AddDays(6))).Violations);
        Assert.Equal(ScheduleRuleCodes.WeeklyOvertime, violation.RuleType);
    }
}
