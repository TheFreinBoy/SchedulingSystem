using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.UnitTests.Support;

namespace SchedulingSystem.UnitTests.Scheduling;

public class ScheduleGeneratorTests
{
    private static readonly DateOnly Start = Build.Monday;
    private static readonly DateOnly End = Build.Monday.AddDays(27);

    private static InMemorySchedule Store(int employees, int work, int off, int maxHours, params ShiftType[] shiftTypes)
    {
        var store = new InMemorySchedule();
        store.ShiftTypes.AddRange(shiftTypes);
        for (int id = 1; id <= employees; id++)
            store.Employees.Add(Build.Employee(id, work, off, maxHours));
        return store;
    }

    private static InMemorySchedule ThreeShiftStore() => Store(
        10, 5, 2, 40,
        Build.ShiftType(1, "06:00", "14:00", staff: 2, weekendStaff: 1),
        Build.ShiftType(2, "14:00", "22:00", staff: 2, weekendStaff: 1),
        Build.ShiftType(3, "22:00", "06:00", staff: 2));

    /// <summary>Головний інваріант: на кожну зміну припадає рівно стільки місць, скільки вимагає норма.</summary>
    private static void AssertSlotsMatchNorms(InMemorySchedule store)
    {
        for (var date = Start; date <= End; date = date.AddDays(1))
        {
            foreach (var shift in store.ShiftTypes)
            {
                Assert.Equal(
                    shift.GetRequiredStaffCount(date),
                    store.Assignments.Count(a => a.Date == date && a.ShiftTypeId == shift.Id));
            }
        }
    }

    private static async Task AssertNoRuleViolationsAsync(InMemorySchedule store)
    {
        var report = await store.AuditAsync(Start, End);
        Assert.DoesNotContain(report.Violations, v => v.RuleType != ScheduleRuleCodes.Understaffed);
    }

    public static TheoryData<int, int, int, int> Patterns => new()
    {
        // працівників, робочих, вихідних, годин на тиждень
        { 4, 2, 2, 60 },
        { 6, 3, 3, 60 },
        { 7, 5, 2, 40 },
        { 3, 1, 3, 48 },
        { 2, 5, 2, 40 }, // свідома нестача людей
    };

    [Theory]
    [MemberData(nameof(Patterns))]
    public async Task Generated_schedule_never_breaks_the_rules(int employees, int work, int off, int maxHours)
    {
        var store = Store(
            employees, work, off, maxHours,
            Build.ShiftType(1, "08:00", "20:00"),
            Build.ShiftType(2, "20:00", "08:00"));

        var result = await store.GenerateAsync(Start, End);

        AssertSlotsMatchNorms(store);
        await AssertNoRuleViolationsAsync(store);
        Assert.Equal(store.Assigned.Count(), result.AssignedCount);
        Assert.Equal(store.Assignments.Count - store.Assigned.Count(), result.VacantCount);
    }

    [Fact]
    public async Task Sufficient_staff_gives_full_coverage()
    {
        var store = ThreeShiftStore();

        var result = await store.GenerateAsync(Start, End);
        var report = await store.AuditAsync(Start, End);

        Assert.Equal(0, result.VacantCount);
        Assert.Equal(100, report.CoveragePercent);
        Assert.Empty(report.Violations);
    }

    [Fact]
    public async Task Load_is_distributed_evenly()
    {
        var store = ThreeShiftStore();
        await store.GenerateAsync(Start, End);

        var hours = store.Employees
            .Select(e => store.Assigned.Where(a => a.EmployeeId == e.Id).Sum(a => a.GetDurationHours()))
            .ToList();

        Assert.True(hours.Max() - hours.Min() <= 16, $"Різниця навантаження: {hours.Min()}–{hours.Max()} год.");
    }

    [Fact]
    public async Task Weekend_shifts_are_distributed_evenly()
    {
        var store = ThreeShiftStore();
        await store.GenerateAsync(Start, End);

        var weekends = store.Employees
            .Select(e => store.Assigned.Count(a =>
                a.EmployeeId == e.Id && a.Date.DayOfWeek is (DayOfWeek.Saturday or DayOfWeek.Sunday)))
            .ToList();

        Assert.True(weekends.Max() - weekends.Min() <= 2, $"Змін у вихідні: {weekends.Min()}–{weekends.Max()}.");
    }

    [Fact]
    public async Task Same_input_gives_the_same_schedule()
    {
        var first = ThreeShiftStore();
        var second = ThreeShiftStore();
        await first.GenerateAsync(Start, End);
        await second.GenerateAsync(Start, End);

        Assert.True(first.Snapshot().SetEquals(second.Snapshot()));
    }

    [Fact]
    public async Task Repeated_generation_changes_nothing()
    {
        var store = Store(2, 5, 2, 40, Build.ShiftType(1, staff: 2));
        await store.GenerateAsync(Start, End);
        var before = store.Snapshot();
        int count = store.Assignments.Count;

        var result = await store.GenerateAsync(Start, End);

        Assert.Equal(0, result.AssignedCount);
        Assert.Equal(count, store.Assignments.Count);
        Assert.True(before.SetEquals(store.Snapshot()));
    }

    [Fact]
    public async Task Existing_assignments_are_kept()
    {
        var store = ThreeShiftStore();
        var manual = Build.Assignment(Start.AddDays(3), store.ShiftTypes[0], 4, ShiftAssignmentStatuses.Manual);
        store.Assignments.Add(manual);

        await store.GenerateAsync(Start, End);

        Assert.Contains(manual, store.Assignments);
        Assert.Equal(4, manual.EmployeeId);
        AssertSlotsMatchNorms(store);
    }

    [Fact]
    public async Task Schedule_respects_shifts_worked_before_the_period()
    {
        var shift = Build.ShiftType(1);
        var store = Store(1, 5, 2, 40, shift);
        for (int i = 1; i <= 5; i++)
            store.Assignments.Add(Build.Assignment(Start.AddDays(-i), shift, 1));

        await store.GenerateAsync(Start, Start.AddDays(2));

        Assert.Equal([Start.AddDays(2)], store.Assigned.Where(a => a.Date >= Start).Select(a => a.Date));
    }

    [Fact]
    public async Task Only_the_selected_position_is_scheduled()
    {
        var store = Store(3, 5, 2, 40, Build.ShiftType(1), Build.ShiftType(2, positionId: 2));
        store.Employees.Add(Build.Employee(100, positionId: 2));

        await store.GenerateAsync(Start, End, positionId: 2);

        Assert.NotEmpty(store.Assigned);
        Assert.All(store.Assignments, a => Assert.Equal(2, a.ShiftTypeId));
        Assert.All(store.Assigned, a => Assert.Equal(100, a.EmployeeId));
    }

    [Fact]
    public async Task Archived_and_absent_employees_get_no_shifts()
    {
        var store = ThreeShiftStore();
        store.Employees[0].IsActive = false;
        Build.Absence(store.Employees[1], Start, End);

        await store.GenerateAsync(Start, End);

        Assert.DoesNotContain(store.Assigned, a => a.EmployeeId is 1 or 2);
    }

    [Fact]
    public async Task Empty_or_reversed_period_is_ignored()
    {
        var store = ThreeShiftStore();
        Assert.Equal(0, (await store.GenerateAsync(End, Start)).AssignedCount);
        Assert.Empty(store.Assignments);
    }

    // --- Перебудова

    [Fact]
    public async Task Rebuild_of_a_valid_schedule_changes_nothing()
    {
        var store = ThreeShiftStore();
        await store.GenerateAsync(Start, End);
        var before = store.Assignments.ToList();
        int saves = store.SaveCount;

        var result = await store.GenerateAsync(Start, End, rebuild: true);

        Assert.Equal((0, 0, 0), (result.ReleasedCount, result.AssignedCount, result.RelocatedCount));
        Assert.Equal(before, store.Assignments);
        Assert.Equal(saves, store.SaveCount);
    }

    [Fact]
    public async Task Plain_generation_leaves_shifts_of_an_absent_employee()
    {
        var store = ThreeShiftStore();
        await store.GenerateAsync(Start, End);
        Build.Absence(store.Employees[0], Start, End);

        await store.GenerateAsync(Start, End);

        Assert.Contains(store.Assigned, a => a.EmployeeId == 1);
    }

    [Fact]
    public async Task Rebuild_replaces_an_absent_employee()
    {
        var store = ThreeShiftStore();
        await store.GenerateAsync(Start, End);
        var absentFrom = Start.AddDays(7);
        var absentTo = Start.AddDays(13);
        Build.Absence(store.Employees[0], absentFrom, absentTo);
        int affected = store.Assigned.Count(a => a.EmployeeId == 1 && a.Date >= absentFrom && a.Date <= absentTo);

        var result = await store.GenerateAsync(Start, End, rebuild: true);

        Assert.True(affected > 0);
        Assert.Equal(affected, result.ReleasedCount);
        Assert.Equal(0, result.VacantCount);
        AssertSlotsMatchNorms(store);
        await AssertNoRuleViolationsAsync(store);
    }

    [Fact]
    public async Task Rebuild_replaces_an_archived_employee()
    {
        var store = ThreeShiftStore();
        await store.GenerateAsync(Start, End);
        store.Employees[0].IsActive = false;

        await store.GenerateAsync(Start, End, rebuild: true);

        Assert.DoesNotContain(store.Assigned, a => a.EmployeeId == 1);
        AssertSlotsMatchNorms(store);
        await AssertNoRuleViolationsAsync(store);
    }

    [Fact]
    public async Task Rebuild_releases_shifts_above_a_reduced_norm()
    {
        var store = ThreeShiftStore();
        await store.GenerateAsync(Start, End);
        foreach (var norm in store.ShiftTypes[2].StaffingNorms)
            norm.RequiredStaffCount = 1;

        var result = await store.GenerateAsync(Start, End, rebuild: true);

        Assert.Equal(28, result.ReleasedCount);
        AssertSlotsMatchNorms(store);
    }

    [Fact]
    public async Task Rebuild_never_touches_manual_shifts_and_reports_their_conflicts()
    {
        var store = ThreeShiftStore();
        await store.GenerateAsync(Start, End);
        var manual = store.Assigned.First(a => a.Date == Start.AddDays(10));
        manual.Status = ShiftAssignmentStatuses.Manual;
        int employeeId = manual.EmployeeId!.Value;
        Build.Absence(store.Employees.Single(e => e.Id == employeeId), manual.Date, manual.Date);

        var result = await store.GenerateAsync(Start, End, rebuild: true);

        Assert.Contains(manual, store.Assignments);
        Assert.Equal(employeeId, manual.EmployeeId);
        Assert.Equal(1, result.ManualConflictsCount);
    }

    [Fact]
    public async Task Rebuild_does_not_change_days_outside_the_period()
    {
        var store = ThreeShiftStore();
        await store.GenerateAsync(Start, End);
        store.Employees[0].IsActive = false;
        var from = Start.AddDays(14);
        var before = store.Assignments.Where(a => a.Date < from).ToList();

        await store.GenerateAsync(from, End, rebuild: true);

        Assert.Equal(before, store.Assignments.Where(a => a.Date < from));
    }
}
