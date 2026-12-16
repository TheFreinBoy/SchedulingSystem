using System.Net;
using System.Net.Http.Json;
using SchedulingSystem.Application.DTOs.Availabilities;
using SchedulingSystem.Application.DTOs.Notifications;

namespace SchedulingSystem.IntegrationTests;

/// <summary>Запити на відсутність: від надсилання працівником до рішення адміністратора.</summary>
public class AbsenceRequestTests(ApiFixture api) : ApiTestBase(api)
{
    private const string Path = "api/EmployeeAvailabilities";

    private sealed record Arranged(int PositionId, int EmployeeId, int ColleagueId, int ShiftTypeId, HttpClient Employee);

    private async Task<Arranged> ArrangeAsync()
    {
        int positionId = await Api.CreatePositionAsync();
        int employeeId = await Api.CreateEmployeeAsync(positionId);
        return new Arranged(
            positionId,
            employeeId,
            await Api.CreateEmployeeAsync(positionId),
            await Api.CreateShiftTypeAsync(positionId, staff: 2),
            await Api.CreateEmployeeClientAsync(employeeId));
    }

    private static object Body(int employeeId, DateOnly start, DateOnly end) =>
        new { employeeId, startDate = start, endDate = end, absenceTypeId = 1 };

    private async Task<EmployeeAvailabilityDto> GetSingleAsync(int employeeId) =>
        Assert.Single((await Client.GetFromJsonAsync<List<EmployeeAvailabilityDto>>($"{Path}?employeeId={employeeId}"))!);

    private static async Task RequestAsync(Arranged a, DateOnly start, DateOnly end) =>
        await ReadMessageAsync(await a.Employee.PostAsJsonAsync(Path, Body(a.EmployeeId, start, end)));

    private Task<HttpResponseMessage> ReviewAsync(EmployeeAvailabilityDto request, bool approve, string? comment = null) =>
        Client.PostAsJsonAsync($"{Path}/{request.Id}/Review", new { approve, comment, updatedAt = request.UpdatedAt });

    private static async Task<NotificationFeedDto> GetFeedAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<NotificationFeedDto>("api/Notifications"))!;

    [Fact]
    public async Task Request_affects_the_schedule_only_after_approval()
    {
        var a = await ArrangeAsync();
        await RequestAsync(a, Monday, Monday);

        var request = await GetSingleAsync(a.EmployeeId);
        Assert.Equal("Pending", request.Status);

        await GenerateAsync(a.PositionId, Monday, Monday);
        Assert.Contains(await GetScheduleAsync(a.PositionId), s => s.EmployeeId == a.EmployeeId);

        var result = await ReadMessageAsync(await ReviewAsync(request, approve: true));
        Assert.Equal("Запит схвалено.", result.Message);
        Assert.Contains("призначені зміни (1 шт.)", result.Warning);

        await GenerateAsync(a.PositionId, Monday, Monday, rebuild: true);
        Assert.DoesNotContain(await GetScheduleAsync(a.PositionId), s => s.EmployeeId == a.EmployeeId);
    }

    [Fact]
    public async Task Rejected_request_frees_the_dates_and_can_be_resubmitted()
    {
        var a = await ArrangeAsync();
        await RequestAsync(a, Monday, Monday.AddDays(2));
        await AssertProblemAsync(
            await a.Employee.PostAsJsonAsync(Path, Body(a.EmployeeId, Monday, Monday)), HttpStatusCode.Conflict, "перетинається");

        await ReadMessageAsync(await ReviewAsync(await GetSingleAsync(a.EmployeeId), approve: false, "Немає заміни"));
        var rejected = await GetSingleAsync(a.EmployeeId);
        Assert.Equal(("Rejected", "Немає заміни"), (rejected.Status, rejected.ReviewComment));

        // Повторний запит на ті самі дати не блокує ні перевірка сервісу, ні обмеження бази.
        await RequestAsync(a, Monday, Monday);
        await AssertProblemAsync(
            await a.Employee.PutAsJsonAsync($"{Path}/{rejected.Id}", Body(a.EmployeeId, Monday, Monday)), HttpStatusCode.Conflict, "перетинається");

        await ReadMessageAsync(
            await a.Employee.PutAsJsonAsync($"{Path}/{rejected.Id}", Body(a.EmployeeId, Monday.AddDays(7), Monday.AddDays(8))));
        var resubmitted = (await a.Employee.GetFromJsonAsync<List<EmployeeAvailabilityDto>>(Path))!.Single(r => r.Id == rejected.Id);
        Assert.Equal(("Pending", null), (resubmitted.Status, resubmitted.ReviewComment));
    }

    [Fact]
    public async Task Admin_cannot_approve_a_version_they_have_not_seen()
    {
        var a = await ArrangeAsync();
        await RequestAsync(a, Monday, Monday);
        var seen = await GetSingleAsync(a.EmployeeId);

        await ReadMessageAsync(await a.Employee.PutAsJsonAsync($"{Path}/{seen.Id}", Body(a.EmployeeId, Monday, Monday.AddDays(20))));

        await AssertProblemAsync(await ReviewAsync(seen, approve: true), HttpStatusCode.Conflict, "щойно змінив");
        Assert.Equal("Pending", (await GetSingleAsync(a.EmployeeId)).Status);
    }

    [Fact]
    public async Task Simultaneous_decisions_leave_a_single_result()
    {
        var a = await ArrangeAsync();

        for (int i = 0; i < 10; i++)
        {
            await RequestAsync(a, Monday, Monday);
            var request = await GetSingleAsync(a.EmployeeId);
            int before = (await GetFeedAsync(a.Employee)).UnreadCount;

            var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(n => ReviewAsync(request, approve: n % 2 == 0)));

            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
            Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
            Assert.Equal(before + 1, (await GetFeedAsync(a.Employee)).UnreadCount);
            await ReadMessageAsync(await Client.DeleteAsync($"{Path}/{request.Id}"));
            await a.Employee.PostAsJsonAsync("api/Notifications/Read", new { upToId = int.MaxValue });
        }
    }

    [Fact]
    public async Task Approved_absence_can_only_be_cancelled_by_the_employee_before_it_starts()
    {
        var a = await ArrangeAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);

        await RequestAsync(a, Monday, Monday);
        var future = await GetSingleAsync(a.EmployeeId);
        await ReviewAsync(future, approve: true);

        await AssertProblemAsync(
            await a.Employee.PutAsJsonAsync($"{Path}/{future.Id}", Body(a.EmployeeId, Monday, Monday)), HttpStatusCode.Conflict, "змінити не можна");
        await AssertProblemAsync(await ReviewAsync(await GetSingleAsync(a.EmployeeId), approve: false), HttpStatusCode.Conflict, "уже розглянуто");
        Assert.Equal("Відсутність скасовано.", (await ReadMessageAsync(await a.Employee.DeleteAsync($"{Path}/{future.Id}"))).Message);

        await AddAbsenceAsync(a.EmployeeId, today, today.AddDays(3));
        var current = await GetSingleAsync(a.EmployeeId);
        await AssertProblemAsync(await a.Employee.DeleteAsync($"{Path}/{current.Id}"), HttpStatusCode.Conflict, "уже почалася");
        await ReadMessageAsync(await Client.DeleteAsync($"{Path}/{current.Id}"));
    }

    [Fact]
    public async Task Admin_decides_on_requests_instead_of_editing_them()
    {
        var a = await ArrangeAsync();
        await RequestAsync(a, Monday, Monday);
        var request = await GetSingleAsync(a.EmployeeId);

        await AssertProblemAsync(
            await Client.PutAsJsonAsync($"{Path}/{request.Id}", Body(a.EmployeeId, Monday, Monday)), HttpStatusCode.Conflict, "схвалити або відхилити");
    }

    [Fact]
    public async Task Impact_lists_affected_shifts_and_absent_colleagues()
    {
        var a = await ArrangeAsync();
        await GenerateAsync(a.PositionId, Monday, Monday.AddDays(1));
        await AddAbsenceAsync(a.ColleagueId, Monday.AddDays(1), Monday.AddDays(9));
        int stranger = await Api.CreateEmployeeAsync(await Api.CreatePositionAsync());
        await AddAbsenceAsync(stranger, Monday, Monday.AddDays(5));
        await RequestAsync(a, Monday.AddDays(1), Monday.AddDays(3));

        var impact = await Client.GetFromJsonAsync<AbsenceImpactDto>($"{Path}/{(await GetSingleAsync(a.EmployeeId)).Id}/Impact");

        Assert.Equal(Monday.AddDays(1), Assert.Single(impact!.Shifts).Date);
        Assert.Equal((Monday.AddDays(1), Monday.AddDays(9)), Assert.Single(impact.AbsentColleagues) is var c ? (c.StartDate, c.EndDate) : default);
    }

    // --- Сповіщення

    [Fact]
    public async Task Both_sides_are_notified_about_the_request()
    {
        var a = await ArrangeAsync();
        await RequestAsync(a, Monday, Monday.AddDays(2));
        var request = await GetSingleAsync(a.EmployeeId);
        string period = $"{Monday:dd.MM.yyyy}–{Monday.AddDays(2):dd.MM.yyyy}";

        var adminItem = (await GetFeedAsync(Client)).Items[0];
        Assert.Equal("AbsenceRequest", adminItem.Type);
        Assert.Contains("просить відсутність", adminItem.Message);
        Assert.Contains(period, adminItem.Message);
        Assert.Empty((await GetFeedAsync(a.Employee)).Items);

        await ReviewAsync(request, approve: false, "Немає заміни");

        var feed = await GetFeedAsync(a.Employee);
        Assert.Equal(1, feed.UnreadCount);
        var item = Assert.Single(feed.Items);
        Assert.Equal("AbsenceDecision", item.Type);
        Assert.Contains("відхилено", item.Message);
        Assert.Contains("Немає заміни", item.Message);
        Assert.Contains(period, item.Message);
    }

    [Fact]
    public async Task Marking_as_read_keeps_newer_and_foreign_notifications_unread()
    {
        var a = await ArrangeAsync();
        var colleague = await Api.CreateEmployeeClientAsync(a.ColleagueId);
        await AddAbsenceAsync(a.EmployeeId, Monday, Monday);
        int seenId = (await GetFeedAsync(a.Employee)).Items[0].Id;
        await AddAbsenceAsync(a.EmployeeId, Monday.AddDays(5), Monday.AddDays(5));
        await AddAbsenceAsync(a.ColleagueId, Monday, Monday);

        await colleague.PostAsJsonAsync("api/Notifications/Read", new { upToId = seenId });
        Assert.Equal(2, (await GetFeedAsync(a.Employee)).UnreadCount);

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await a.Employee.PostAsJsonAsync("api/Notifications/Read", new { upToId = seenId })).StatusCode);

        Assert.Equal([false, true], (await GetFeedAsync(a.Employee)).Items.Select(n => n.IsRead));
        Assert.Equal(1, (await GetFeedAsync(colleague)).UnreadCount);
    }

    [Fact]
    public async Task Publication_notifies_only_employees_whose_shifts_changed()
    {
        var a = await ArrangeAsync();
        var colleague = await Api.CreateEmployeeClientAsync(a.ColleagueId);
        async Task PublishAsync() => await ReadMessageAsync(await Client.PostAsJsonAsync(
            "api/PublishedSchedule", new { startDate = Monday, endDate = Monday.AddDays(1), positionId = a.PositionId }));

        await AssignAsync(Monday, a.EmployeeId, a.ShiftTypeId);
        await PublishAsync();
        Assert.Contains($"Змінено днів: 1 ({Monday:dd.MM.yyyy})", Assert.Single((await GetFeedAsync(a.Employee)).Items).Message);
        Assert.Empty((await GetFeedAsync(colleague)).Items);

        await AssignAsync(Monday.AddDays(1), a.ColleagueId, a.ShiftTypeId);
        await PublishAsync();
        Assert.Single((await GetFeedAsync(a.Employee)).Items);
        Assert.Equal("SchedulePublished", Assert.Single((await GetFeedAsync(colleague)).Items).Type);
    }

    [Fact]
    public async Task My_schedule_shows_own_published_shifts_only()
    {
        var a = await ArrangeAsync();
        await AssignAsync(Monday, a.EmployeeId, a.ShiftTypeId);
        await AssignAsync(Monday.AddDays(1), a.ColleagueId, a.ShiftTypeId);
        await Client.PostAsJsonAsync("api/PublishedSchedule", new { startDate = Monday, endDate = Monday.AddDays(1), positionId = a.PositionId });
        await AssignAsync(Monday.AddDays(2), a.EmployeeId, a.ShiftTypeId);

        var mine = await a.Employee.GetFromJsonAsync<Application.DTOs.Schedule.MyScheduleDto>("api/MySchedule");

        Assert.Equal(Monday, mine!.NextShift!.Date);
        Assert.Equal(Monday.AddDays(1), mine.PublishedUntil);
        Assert.Equal([Monday], Assert.Single(mine.Weeks).Shifts.Select(s => s.Date));
        await AssertProblemAsync(await Client.GetAsync("api/MySchedule"), HttpStatusCode.Forbidden, "не пов'язаний");
    }
}
