using System.Net;
using System.Net.Http.Json;
using SchedulingSystem.Application.DTOs.Schedule;

namespace SchedulingSystem.IntegrationTests;

public class ScheduleApiTests(ApiFixture api) : ApiTestBase(api)
{
    private static readonly DateOnly Friday = Monday.AddDays(4);

    private async Task<(int PositionId, List<int> Employees, int ShiftTypeId)> ArrangeAsync(int employees, int staff)
    {
        int positionId = await Api.CreatePositionAsync();
        var ids = new List<int>();
        for (int i = 0; i < employees; i++)
            ids.Add(await Api.CreateEmployeeAsync(positionId));
        return (positionId, ids, await Api.CreateShiftTypeAsync(positionId, staff));
    }

    [Fact]
    public async Task Generation_is_saved_and_passes_the_audit()
    {
        var (positionId, _, _) = await ArrangeAsync(employees: 3, staff: 2);

        await ReadMessageAsync(await GenerateAsync(positionId, Monday, Friday));

        var schedule = await GetScheduleAsync(positionId);
        Assert.Equal(10, schedule.Count);
        Assert.All(schedule, s => Assert.Equal("Generated", s.Status));

        var report = await Client.GetFromJsonAsync<ScheduleAuditReportDto>(
            $"api/ShiftAssignments/Validate?startDate={Monday:yyyy-MM-dd}&endDate={Friday:yyyy-MM-dd}&positionId={positionId}");
        Assert.Equal(100, report!.CoveragePercent);
        Assert.Empty(report.Violations);
    }

    [Fact]
    public async Task Shortage_covers_the_weekend_and_names_how_many_people_are_missing()
    {
        var (positionId, _, _) = await ArrangeAsync(employees: 4, staff: 4);
        var sunday = Monday.AddDays(6);

        var response = await ReadMessageAsync(await GenerateAsync(positionId, Monday, sunday));

        Assert.Contains("Вакантних місць: 8.", response.Warning);
        Assert.Matches("Бракує працівників: .+ — приблизно 2\\.", response.Warning);

        var schedule = await GetScheduleAsync(positionId);
        Assert.Equal(28, schedule.Count);
        Assert.All(schedule.GroupBy(s => s.Date), day => Assert.InRange(day.Count(s => s.EmployeeId.HasValue), 2, 3));
    }

    [Fact]
    public async Task Rebuild_after_absence_saves_replacements()
    {
        var (positionId, employees, _) = await ArrangeAsync(employees: 3, staff: 2);
        await GenerateAsync(positionId, Monday, Friday);

        var absence = await ReadMessageAsync(await AddAbsenceAsync(employees[0], Monday, Friday));
        Assert.Contains("перебудуйте графік", absence.Warning);

        await ReadMessageAsync(await GenerateAsync(positionId, Monday, Friday, rebuild: true));

        var schedule = await GetScheduleAsync(positionId);
        Assert.Equal(10, schedule.Count);
        Assert.DoesNotContain(schedule, s => s.EmployeeId == employees[0]);
    }

    [Fact]
    public async Task Rebuild_can_move_other_employees_without_breaking_the_unique_index()
    {
        var (positionId, employees, _) = await ArrangeAsync(employees: 3, staff: 0);
        int morning = await CreateShiftAsync("Ранок", "06:00:00", "14:00:00");
        int evening = await CreateShiftAsync("Вечір", "14:00:00", "22:00:00");
        var tuesday = Monday.AddDays(1);

        // Після вечірньої зміни в понеділок перший працівник не може вийти зранку у вівторок, лише ввечері.
        await ReadMessageAsync(await AssignAsync(Monday, employees[0], evening));
        await ReadMessageAsync(await GenerateAsync(positionId, tuesday, tuesday));
        int onMorning = await GetAssignedAsync(morning);
        int onEvening = await GetAssignedAsync(evening);
        Assert.DoesNotContain(employees[0], new[] { onMorning, onEvening });

        // Ранкове місце звільнилося: закрити його можна, лише перевівши туди того, хто мав вийти ввечері.
        (await Client.DeleteAsync($"api/Employees/{onMorning}")).EnsureSuccessStatusCode();
        var result = await ReadMessageAsync(await GenerateAsync(positionId, tuesday, tuesday, rebuild: true));

        Assert.Contains("переставлено: 1.", result.Message);
        Assert.Equal(onEvening, await GetAssignedAsync(morning));
        Assert.Equal(employees[0], await GetAssignedAsync(evening));

        async Task<int> CreateShiftAsync(string code, string start, string end)
        {
            var response = await Client.PostAsJsonAsync("api/ShiftTypes", ApiFixture.ShiftType(positionId, 1, code, start, end));
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<IdOnly>())!.Id;
        }

        async Task<int> GetAssignedAsync(int shiftTypeId) =>
            (await GetScheduleAsync(positionId)).Single(s => s.Date == tuesday && s.ShiftTypeId == shiftTypeId).EmployeeId!.Value;
    }

    [Fact]
    public async Task Past_days_cannot_be_rebuilt()
    {
        var (positionId, _, _) = await ArrangeAsync(employees: 1, staff: 1);
        var yesterday = DateOnly.FromDateTime(DateTime.Today).AddDays(-1);

        await AssertProblemAsync(
            await GenerateAsync(positionId, yesterday.AddDays(-5), yesterday, rebuild: true),
            HttpStatusCode.BadRequest,
            "майбутні дні");
    }

    [Fact]
    public async Task Manual_assignment_fills_the_vacancy()
    {
        var (positionId, _, shiftTypeId) = await ArrangeAsync(employees: 0, staff: 2);
        await GenerateAsync(positionId, Monday, Monday);
        int employeeId = await Api.CreateEmployeeAsync(positionId);

        await ReadMessageAsync(await AssignAsync(Monday, employeeId, shiftTypeId));

        var schedule = await GetScheduleAsync(positionId);
        Assert.Equal(["Manual", "Unassigned"], schedule.Select(s => s.Status).Order());
    }

    [Fact]
    public async Task Moving_a_required_shift_leaves_a_vacancy_and_takes_one()
    {
        var (positionId, employees, shiftTypeId) = await ArrangeAsync(employees: 1, staff: 1);
        await AssignAsync(Monday, employees[0], shiftTypeId);
        await AssignAsync(Monday.AddDays(1), null, shiftTypeId);
        var assigned = (await GetScheduleAsync(positionId)).Single(s => s.EmployeeId.HasValue);

        var result = await ReadMessageAsync(await UpdateAsync(assigned.Id, Monday.AddDays(1), employees[0], shiftTypeId));

        Assert.Contains("вакантне", result.Message);
        var schedule = await GetScheduleAsync(positionId);
        Assert.Equal(2, schedule.Count);
        Assert.Null(schedule.Single(s => s.Date == Monday).EmployeeId);
        Assert.Equal(employees[0], schedule.Single(s => s.Date == Monday.AddDays(1)).EmployeeId);
    }

    [Fact]
    public async Task Clearing_keeps_manual_shifts_unless_asked()
    {
        var (positionId, employees, shiftTypeId) = await ArrangeAsync(employees: 3, staff: 2);
        await AssignAsync(Monday, employees[0], shiftTypeId);
        await GenerateAsync(positionId, Monday, Friday);

        Assert.Contains("Збережено ручних: 1", (await ReadMessageAsync(await ClearAsync(positionId, Monday, Friday))).Message);
        Assert.Equal("Manual", Assert.Single(await GetScheduleAsync(positionId)).Status);

        await ClearAsync(positionId, Monday, Friday, includeManual: true);
        Assert.Empty(await GetScheduleAsync(positionId));
    }

    [Fact]
    public async Task Second_shift_on_the_same_day_returns_conflict()
    {
        var (positionId, employees, shiftTypeId) = await ArrangeAsync(employees: 1, staff: 1);
        await AssignAsync(Monday, employees[0], shiftTypeId);

        await AssertProblemAsync(
            await AssignAsync(Monday, employees[0], shiftTypeId),
            HttpStatusCode.Conflict,
            "вже має призначену зміну");
        Assert.Single(await GetScheduleAsync(positionId));
    }

    [Fact]
    public async Task Changing_shift_hours_does_not_rewrite_existing_assignments()
    {
        var (positionId, employees, shiftTypeId) = await ArrangeAsync(employees: 1, staff: 1);
        await AssignAsync(Monday, employees[0], shiftTypeId);

        (await Client.PutAsJsonAsync(
            $"api/ShiftTypes/{shiftTypeId}",
            ApiFixture.ShiftType(positionId, start: "10:00:00", end: "20:00:00"))).EnsureSuccessStatusCode();
        await AssignAsync(Monday.AddDays(1), employees[0], shiftTypeId);

        var schedule = await GetScheduleAsync(positionId);
        Assert.Equal(new TimeOnly(8, 0), schedule.Single(s => s.Date == Monday).StartTime);
        Assert.Equal(new TimeOnly(10, 0), schedule.Single(s => s.Date == Monday.AddDays(1)).StartTime);
    }

    private sealed record IdOnly(int Id);
}
