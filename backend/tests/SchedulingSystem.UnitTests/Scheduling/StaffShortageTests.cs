using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.UnitTests.Support;

namespace SchedulingSystem.UnitTests.Scheduling;

/// <summary>Пояснення вакансій у звіті перевірки: чому місце порожнє і скільки людей бракує.</summary>
public class StaffShortageTests
{
    private static readonly DateOnly Start = Build.Monday;
    private static readonly DateOnly End = Build.Monday.AddDays(27);

    private static InMemorySchedule Store(ShiftType shiftType, params Employee[] employees)
    {
        var store = new InMemorySchedule();
        store.ShiftTypes.Add(shiftType);
        store.Employees.AddRange(employees);
        return store;
    }

    private static Employee[] Staff(int count, int work = 5, int off = 2, int hours = 40) =>
        Enumerable.Range(1, count).Select(id => Build.Employee(id, work, off, hours)).ToArray();

    private static async Task<string> ExplainAsync(InMemorySchedule store, DateOnly date)
    {
        var report = await store.AuditAsync(date, date);
        return report.Violations.Single(v => v.RuleType == ScheduleRuleCodes.Understaffed).Description;
    }

    [Fact]
    public async Task Shortage_is_counted_in_people_with_the_usual_terms()
    {
        // Потрібно 112 змін, четверо за графіком 5/2 закривають 80, ще 32 — це півтори людини.
        var store = Store(Build.ShiftType(1, staff: 4), Staff(4));
        await store.GenerateAsync(Start, End);

        var shortage = Assert.Single((await store.AuditAsync(Start, End)).StaffShortages);

        Assert.Equal(new StaffShortageDto("Посада 1", 4, 112, 80, 2), shortage);
    }

    [Fact]
    public async Task Hiring_the_advised_number_of_people_closes_all_shifts()
    {
        var store = Store(Build.ShiftType(1, staff: 4), Staff(6));
        await store.GenerateAsync(Start, End);

        var report = await store.AuditAsync(Start, End);

        Assert.Equal(100, report.CoveragePercent);
        Assert.Empty(report.StaffShortages);
    }

    [Fact]
    public async Task Weekly_hours_limit_capacity_below_the_pattern()
    {
        // За графіком 2/2 виходить 14 днів, але 40 годин — це лише три 12-годинні зміни на тиждень.
        var store = Store(Build.ShiftType(1, "08:00", "20:00"), Staff(1, 2, 2, 40));
        Assert.Equal(12, Assert.Single((await store.AuditAsync(Start, End)).StaffShortages).CapacityShifts);
    }

    [Fact]
    public async Task Absence_reduces_capacity()
    {
        var store = Store(Build.ShiftType(1, weekendStaff: 0), Staff(1));
        Assert.Empty((await store.AuditAsync(Start, End)).StaffShortages);

        Build.Absence(store.Employees[0], Start, Start.AddDays(6));

        var shortage = Assert.Single((await store.AuditAsync(Start, End)).StaffShortages);
        Assert.Equal((20, 15, 1), (shortage.RequiredShifts, shortage.CapacityShifts, shortage.AdditionalEmployees));
    }

    [Fact]
    public async Task Position_without_people_needs_at_least_one()
    {
        var store = Store(Build.ShiftType(1));

        var shortage = Assert.Single((await store.AuditAsync(Start, End)).StaffShortages);

        Assert.Equal((0, 2), (shortage.EmployeesCount, shortage.AdditionalEmployees));
        Assert.Contains("немає активних працівників", await ExplainAsync(store, Start));
    }

    [Fact]
    public async Task Vacancy_lists_people_who_can_take_it()
    {
        var store = Store(Build.ShiftType(1, staff: 1), Staff(5));
        Build.Absence(store.Employees[0], Start, Start);

        string text = await ExplainAsync(store, Start);

        Assert.Contains("Можна призначити:", text);
        Assert.DoesNotContain("Прізвище1", text);
        Assert.Contains("Прізвище2", text);
        Assert.Contains("та ще 1", text);
    }

    [Fact]
    public async Task Vacancy_without_candidates_names_each_reason()
    {
        // Субота: 1 працює, 2 відсутній, 3 відпрацював 40 годин, 4 — п'ять днів поспіль, але має запас годин.
        var shift = Build.ShiftType(1, staff: 2);
        var store = Store(shift, [.. Staff(3), Build.Employee(4, maxHours: 60)]);
        var saturday = Start.AddDays(5);
        store.Assignments.Add(Build.Assignment(saturday, shift, 1));
        Build.Absence(store.Employees[1], saturday, saturday);
        for (int day = 0; day < 5; day++)
        {
            store.Assignments.Add(Build.Assignment(Start.AddDays(day), shift, 3));
            store.Assignments.Add(Build.Assignment(Start.AddDays(day), shift, 4));
        }

        Assert.Equal(
            "Призначено 1 з 2 працівників. Вільних працівників немає (уже працюють цього дня: 1, відсутні: 1, " +
            "вичерпали тижневу норму годин: 1, мають вихідні за своїм графіком: 1).",
            await ExplainAsync(store, saturday));
    }
}
