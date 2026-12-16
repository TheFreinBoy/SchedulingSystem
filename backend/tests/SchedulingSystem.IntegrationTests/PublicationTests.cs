using System.Net;
using System.Net.Http.Json;
using SchedulingSystem.Application.DTOs.Schedule;

namespace SchedulingSystem.IntegrationTests;

public class PublicationTests(ApiFixture api) : ApiTestBase(api)
{
    private async Task<(int PositionId, List<int> Employees, int ShiftTypeId)> ArrangeAsync(int employees, int staff)
    {
        int positionId = await Api.CreatePositionAsync();
        var ids = new List<int>();
        for (int i = 0; i < employees; i++)
            ids.Add(await Api.CreateEmployeeAsync(positionId));
        return (positionId, ids, await Api.CreateShiftTypeAsync(positionId, staff));
    }

    private static async Task<List<PublishedShiftDto>> GetPublishedAsync(HttpClient client, int positionId) =>
        (await client.GetFromJsonAsync<List<PublishedShiftDto>>($"api/PublishedSchedule?positionId={positionId}"))!;

    private async Task<PublicationStatusDto> GetStatusAsync(int positionId) =>
        (await Client.GetFromJsonAsync<PublicationStatusDto>($"api/PublishedSchedule/Status?positionId={positionId}"))!;

    private Task<HttpResponseMessage> PublishAsync(int positionId, DateOnly start, DateOnly end) =>
        Client.PostAsJsonAsync("api/PublishedSchedule", new { startDate = start, endDate = end, positionId });

    [Fact]
    public async Task Employee_sees_changes_only_after_publication()
    {
        var (positionId, employees, shiftTypeId) = await ArrangeAsync(employees: 3, staff: 2);
        var employee = await Api.CreateEmployeeClientAsync(employees[0]);
        var friday = Monday.AddDays(4);

        await GenerateAsync(positionId, Monday, friday);
        Assert.Empty(await GetPublishedAsync(employee, positionId));
        Assert.Equal(new PublicationStatusDto(5, Monday, friday), await GetStatusAsync(positionId));

        var result = await ReadMessageAsync(await PublishAsync(positionId, Monday, friday));
        Assert.Contains("Оновлено днів: 5", result.Message);
        Assert.Null(result.Warning);

        var published = await GetPublishedAsync(employee, positionId);
        var draft = await GetScheduleAsync(positionId);
        Assert.Equal(
            draft.Select(s => (s.Date, s.EmployeeId, s.ShiftTypeId, s.StartTime, s.EndTime)).Order(),
            published.Select(s => (s.Date, s.EmployeeId, s.ShiftTypeId, s.StartTime, s.EndTime)).Order());
        Assert.Equal(0, (await GetStatusAsync(positionId)).ChangedDaysCount);

        // Чернетку повністю очищено, а працівник і далі бачить оголошений графік.
        await ClearAsync(positionId, Monday, friday, includeManual: true);
        Assert.Equal(published, await GetPublishedAsync(employee, positionId));
        Assert.Equal(5, (await GetStatusAsync(positionId)).ChangedDaysCount);
    }

    [Fact]
    public async Task Only_the_selected_period_and_position_are_published()
    {
        var first = await ArrangeAsync(employees: 2, staff: 1);
        var second = await ArrangeAsync(employees: 2, staff: 1);
        foreach (var position in new[] { first, second })
            await GenerateAsync(position.PositionId, Monday, Monday.AddDays(4));

        await PublishAsync(first.PositionId, Monday, Monday.AddDays(1));

        Assert.Equal(
            [Monday, Monday.AddDays(1)],
            (await GetPublishedAsync(Client, first.PositionId)).Select(s => s.Date));
        Assert.Empty(await GetPublishedAsync(Client, second.PositionId));
        Assert.Equal(new PublicationStatusDto(3, Monday.AddDays(2), Monday.AddDays(4)), await GetStatusAsync(first.PositionId));
    }

    [Fact]
    public async Task Unchanged_shifts_are_not_recreated()
    {
        var (positionId, employees, shiftTypeId) = await ArrangeAsync(employees: 2, staff: 3);
        await GenerateAsync(positionId, Monday, Monday.AddDays(1));
        await PublishAsync(positionId, Monday, Monday.AddDays(1));
        var before = await GetPublishedAsync(Client, positionId);

        Assert.Contains("немає неопублікованих", (await ReadMessageAsync(await PublishAsync(positionId, Monday, Monday.AddDays(1)))).Message);

        // Змінюється лише понеділок: працівника замінено новим.
        int newcomer = await Api.CreateEmployeeAsync(positionId);
        var assigned = (await GetScheduleAsync(positionId)).First(s => s.Date == Monday && s.EmployeeId == employees[0]);
        await UpdateAsync(assigned.Id, Monday, newcomer, shiftTypeId);
        await ReadMessageAsync(await PublishAsync(positionId, Monday, Monday.AddDays(1)));

        var after = await GetPublishedAsync(Client, positionId);
        Assert.Equal(before.Count, after.Count);
        Assert.Equal(newcomer, Assert.Single(after.Except(before)).EmployeeId);
    }

    [Fact]
    public async Task Swapped_employees_are_published_without_index_conflicts()
    {
        int positionId = await Api.CreatePositionAsync();
        int a = await Api.CreateEmployeeAsync(positionId), b = await Api.CreateEmployeeAsync(positionId);
        int day = await Api.CreateShiftTypeAsync(positionId, 1, "Д"), morning = await Api.CreateShiftTypeAsync(positionId, 1, "Р");
        await AssignAsync(Monday, a, day);
        await AssignAsync(Monday, b, morning);
        await PublishAsync(positionId, Monday, Monday);

        await ClearAsync(positionId, Monday, Monday, includeManual: true);
        await AssignAsync(Monday, b, day);
        await AssignAsync(Monday, a, morning);
        await ReadMessageAsync(await PublishAsync(positionId, Monday, Monday));

        Assert.Equal(
            new[] { (day, (int?)b), (morning, (int?)a) }.Order(),
            (await GetPublishedAsync(Client, positionId)).Select(s => (s.ShiftTypeId, s.EmployeeId)).Order());
    }

    [Fact]
    public async Task Publication_warns_about_vacancies_and_violations()
    {
        var (positionId, employees, _) = await ArrangeAsync(employees: 1, staff: 2);
        await GenerateAsync(positionId, Monday, Monday);
        await AddAbsenceAsync(employees[0], Monday, Monday);

        var warning = (await ReadMessageAsync(await PublishAsync(positionId, Monday, Monday))).Warning;

        Assert.Contains("Порушень правил: 1", warning);
        Assert.Contains("Вакантних місць: 1", warning);
    }

    [Fact]
    public async Task Employee_and_shift_type_from_the_published_schedule_are_kept()
    {
        var (positionId, employees, shiftTypeId) = await ArrangeAsync(employees: 1, staff: 1);
        await GenerateAsync(positionId, Monday, Monday);
        await PublishAsync(positionId, Monday, Monday);
        await ClearAsync(positionId, Monday, Monday, includeManual: true);

        await AssertProblemAsync(await Client.DeleteAsync($"api/ShiftTypes/{shiftTypeId}"), HttpStatusCode.Conflict, "використовується");
        Assert.Contains("архів", (await ReadMessageAsync(await Client.DeleteAsync($"api/Employees/{employees[0]}"))).Message);
    }

    [Fact]
    public async Task Reversed_period_is_rejected()
    {
        var (positionId, _, _) = await ArrangeAsync(employees: 0, staff: 1);
        await AssertProblemAsync(await PublishAsync(positionId, Monday, Monday.AddDays(-1)), HttpStatusCode.BadRequest, "пізнішою");
    }
}
