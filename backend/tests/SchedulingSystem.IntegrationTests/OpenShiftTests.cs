using System.Net;
using System.Net.Http.Json;
using SchedulingSystem.Application.DTOs.Notifications;
using SchedulingSystem.Application.DTOs.Schedule;

namespace SchedulingSystem.IntegrationTests;

/// <summary>Відкриті зміни: працівник бере вакансію сам, а понад норму — за згодою адміністратора.</summary>
public class OpenShiftTests(ApiFixture api) : ApiTestBase(api)
{
    private static readonly DateOnly Saturday = Monday.AddDays(5);

    private sealed record Arranged(int PositionId, int ShiftTypeId, int FirstId, HttpClient First, int SecondId, HttpClient Second);

    private async Task<Arranged> ArrangeAsync(string start = "08:00:00", string end = "16:00:00")
    {
        int positionId = await Api.CreatePositionAsync();
        int first = await Api.CreateEmployeeAsync(positionId), second = await Api.CreateEmployeeAsync(positionId);
        var response = await Client.PostAsJsonAsync("api/ShiftTypes", ApiFixture.ShiftType(positionId, staff: 1, start: start, end: end));
        int shiftTypeId = (await response.Content.ReadFromJsonAsync<IdOnly>())!.Id;
        return new Arranged(
            positionId, shiftTypeId,
            first, await Api.CreateEmployeeClientAsync(first),
            second, await Api.CreateEmployeeClientAsync(second));
    }

    private Task PublishAsync(int positionId) =>
        ReadMessageAsync(Client.PostAsJsonAsync(
            "api/PublishedSchedule",
            new { startDate = Monday.AddDays(-7), endDate = Monday.AddDays(14), positionId }));

    private static async Task ReadMessageAsync(Task<HttpResponseMessage> response) => await ReadMessageAsync(await response);

    private async Task OpenAsync(Arranged a, params DateOnly[] dates)
    {
        foreach (var date in dates)
            await ReadMessageAsync(AssignAsync(date, null, a.ShiftTypeId));
        await PublishAsync(a.PositionId);
    }

    /// <summary>Повний робочий тиждень: ще одна зміна перевищує і серію, і 40 годин.</summary>
    private async Task FillWeekAsync(Arranged a, int employeeId)
    {
        for (int day = 0; day < 5; day++)
            await ReadMessageAsync(AssignAsync(Monday.AddDays(day), employeeId, a.ShiftTypeId));
    }

    private static object Slot(Arranged a, DateOnly date, string start = "08:00:00", string end = "16:00:00") =>
        new { date, shiftTypeId = a.ShiftTypeId, startTime = start, endTime = end };

    private static Task<HttpResponseMessage> TakeAsync(HttpClient client, Arranged a, DateOnly date) =>
        client.PostAsJsonAsync("api/OpenShifts/Take", Slot(a, date));

    private static async Task<List<OpenShiftDto>> GetOpenAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<OpenShiftDto>>("api/OpenShifts"))!;

    private async Task<List<OpenShiftRequestDto>> GetRequestsAsync() =>
        (await Client.GetFromJsonAsync<List<OpenShiftRequestDto>>("api/OpenShifts/Requests"))!;

    private Task<HttpResponseMessage> ReviewAsync(int id, bool approve, string? comment = null) =>
        Client.PostAsJsonAsync($"api/OpenShifts/Requests/{id}/Review", new { approve, comment });

    private static async Task<List<NotificationDto>> GetNotificationsAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<NotificationFeedDto>("api/Notifications"))!.Items.ToList();

    private async Task<List<PublishedShiftDto>> GetPublishedAsync(Arranged a) =>
        (await Client.GetFromJsonAsync<List<PublishedShiftDto>>($"api/PublishedSchedule?positionId={a.PositionId}"))!;

    private async Task<int> GetRequestIdAsync(HttpClient client, DateOnly date) =>
        (await GetOpenAsync(client)).Single(s => s.Date == date).RequestId!.Value;

    [Fact]
    public async Task Free_shift_is_assigned_at_once_in_both_versions()
    {
        var a = await ArrangeAsync();
        await OpenAsync(a, Monday);

        var open = Assert.Single(await GetOpenAsync(a.First));
        Assert.Equal((Monday, 1, OpenShiftAvailability.Available, 8.0), (open.Date, open.VacantCount, open.Availability, open.Hours));

        await ReadMessageAsync(TakeAsync(a.First, a, Monday));

        Assert.Equal(a.FirstId, Assert.Single(await GetPublishedAsync(a)).EmployeeId);
        var draft = Assert.Single(await GetScheduleAsync(a.PositionId));
        Assert.Equal((a.FirstId, "Manual"), (draft.EmployeeId, draft.Status));
        Assert.Empty(await GetOpenAsync(a.Second));
        Assert.Equal("OpenShiftTaken", (await GetNotificationsAsync(Client))[0].Type);

        // Чернетка й публікація лишилися однаковими: адміністраторові не треба нічого публікувати.
        var status = await Client.GetFromJsonAsync<PublicationStatusDto>($"api/PublishedSchedule/Status?positionId={a.PositionId}");
        Assert.Equal(0, status!.ChangedDaysCount);
    }

    [Fact]
    public async Task Overtime_needs_approval_and_survives_rebuild()
    {
        var a = await ArrangeAsync();
        await FillWeekAsync(a, a.FirstId);
        await OpenAsync(a, Saturday);

        var open = Assert.Single(await GetOpenAsync(a.First));
        Assert.Equal(OpenShiftAvailability.NeedsApproval, open.Availability);
        Assert.Contains(open.Reasons, r => r.Contains("48 / 40"));

        await ReadMessageAsync(TakeAsync(a.First, a, Saturday));
        Assert.Contains(await GetPublishedAsync(a), s => s.Date == Saturday && s.EmployeeId == null);
        Assert.Equal(OpenShiftAvailability.Requested, Assert.Single(await GetOpenAsync(a.First)).Availability);
        await AssertProblemAsync(await TakeAsync(a.First, a, Saturday), HttpStatusCode.Conflict, "вже надіслано");

        int id = await GetRequestIdAsync(a.First, Saturday);
        var request = (await GetRequestsAsync()).Single(r => r.Id == id);
        Assert.True(request.CanApprove);
        Assert.Contains(request.Reasons, r => r.Contains("48 / 40"));

        await ReadMessageAsync(ReviewAsync(id, approve: true, "Дякуємо"));
        Assert.Contains(await GetPublishedAsync(a), s => s.Date == Saturday && s.EmployeeId == a.FirstId);
        Assert.Contains("Дякуємо", (await GetNotificationsAsync(a.First))[0].Message);
        await AssertProblemAsync(await ReviewAsync(id, approve: false), HttpStatusCode.Conflict, "уже розглянуто");

        await GenerateAsync(a.PositionId, Monday, Saturday, rebuild: true);
        Assert.Contains(await GetScheduleAsync(a.PositionId), s => s.Date == Saturday && s.EmployeeId == a.FirstId);
    }

    [Fact]
    public async Task Rejected_request_cannot_be_repeated_but_others_can_still_take_the_shift()
    {
        var a = await ArrangeAsync();
        await FillWeekAsync(a, a.FirstId);
        await OpenAsync(a, Saturday);
        await ReadMessageAsync(TakeAsync(a.First, a, Saturday));
        await ReadMessageAsync(ReviewAsync(await GetRequestIdAsync(a.First, Saturday), approve: false, "Відпочиньте"));

        var open = Assert.Single(await GetOpenAsync(a.First));
        Assert.Equal((OpenShiftAvailability.Rejected, "Відпочиньте"), (open.Availability, open.ReviewComment));
        await AssertProblemAsync(await TakeAsync(a.First, a, Saturday), HttpStatusCode.Conflict, "уже відхилив");
        await ReadMessageAsync(TakeAsync(a.Second, a, Saturday));
    }

    [Fact]
    public async Task Taking_the_last_place_closes_other_requests()
    {
        var a = await ArrangeAsync();
        await FillWeekAsync(a, a.FirstId);
        await OpenAsync(a, Saturday, Saturday);
        await ReadMessageAsync(TakeAsync(a.First, a, Saturday));
        int id = await GetRequestIdAsync(a.First, Saturday);

        // Перше з двох місць: запит ще має сенс.
        await ReadMessageAsync(TakeAsync(a.Second, a, Saturday));
        Assert.Contains(await GetRequestsAsync(), r => r.Id == id);

        int third = await Api.CreateEmployeeAsync(a.PositionId);
        await ReadMessageAsync(TakeAsync(await Api.CreateEmployeeClientAsync(third), a, Saturday));

        Assert.DoesNotContain(await GetRequestsAsync(), r => r.Id == id);
        Assert.Contains("уже зайняв", (await GetNotificationsAsync(a.First))[0].Message);
    }

    [Fact]
    public async Task Employee_cancels_only_own_request()
    {
        var a = await ArrangeAsync();
        await FillWeekAsync(a, a.FirstId);
        await OpenAsync(a, Saturday);
        await ReadMessageAsync(TakeAsync(a.First, a, Saturday));
        int id = await GetRequestIdAsync(a.First, Saturday);

        await AssertProblemAsync(await a.Second.DeleteAsync($"api/OpenShifts/Requests/{id}"), HttpStatusCode.Forbidden, "власний");
        await ReadMessageAsync(a.First.DeleteAsync($"api/OpenShifts/Requests/{id}"));
        Assert.Equal(OpenShiftAvailability.NeedsApproval, Assert.Single(await GetOpenAsync(a.First)).Availability);
    }

    [Fact]
    public async Task Absence_second_shift_and_short_rest_cannot_be_approved()
    {
        var a = await ArrangeAsync();
        var nightResponse = await Client.PostAsJsonAsync(
            "api/ShiftTypes", ApiFixture.ShiftType(a.PositionId, staff: 1, code: "Н", start: "22:00:00", end: "06:00:00"));
        int night = (await nightResponse.Content.ReadFromJsonAsync<IdOnly>())!.Id;

        // Понеділок: відсутність. Середа: вже є нічна зміна. Четвер: після нічної замало відпочинку.
        await AddAbsenceAsync(a.FirstId, Monday, Monday);
        await ReadMessageAsync(AssignAsync(Monday.AddDays(2), a.FirstId, night));
        await OpenAsync(a, Monday, Monday.AddDays(2), Monday.AddDays(3));

        var open = await GetOpenAsync(a.First);
        Assert.Equal(3, open.Count);
        Assert.All(open, s => Assert.Equal(OpenShiftAvailability.Unavailable, s.Availability));

        string[] reasons = ["відсутність", "вже є зміна", "відпочинок"];
        for (int i = 0; i < open.Count; i++)
        {
            Assert.Contains(reasons[i], string.Join(" ", open[i].Reasons).Replace("уже", "вже"));
            Assert.Equal(HttpStatusCode.Conflict, (await TakeAsync(a.First, a, open[i].Date)).StatusCode);
        }

        Assert.Equal(3, (await GetPublishedAsync(a)).Count(s => s.EmployeeId == null));
    }

    [Fact]
    public async Task Approval_rechecks_the_current_schedule()
    {
        var a = await ArrangeAsync();
        await FillWeekAsync(a, a.FirstId);
        await OpenAsync(a, Saturday);
        await ReadMessageAsync(TakeAsync(a.First, a, Saturday));
        int id = await GetRequestIdAsync(a.First, Saturday);

        await AddAbsenceAsync(a.FirstId, Saturday, Saturday);

        Assert.False((await GetRequestsAsync()).Single(r => r.Id == id).CanApprove);
        await AssertProblemAsync(await ReviewAsync(id, approve: true), HttpStatusCode.Conflict, "недоступний");
        Assert.Contains(await GetPublishedAsync(a), s => s.Date == Saturday && s.EmployeeId == null);
    }

    [Fact]
    public async Task Vacancy_filled_in_the_draft_cannot_be_taken()
    {
        var a = await ArrangeAsync();
        await OpenAsync(a, Monday);
        await ReadMessageAsync(AssignAsync(Monday, a.SecondId, a.ShiftTypeId));

        var open = Assert.Single(await GetOpenAsync(a.First));
        Assert.Equal(OpenShiftAvailability.Unavailable, open.Availability);
        await AssertProblemAsync(await TakeAsync(a.First, a, Monday), HttpStatusCode.Conflict, "саме змінює графік");
    }

    [Fact]
    public async Task Unpublished_foreign_and_started_shifts_are_not_offered()
    {
        var a = await ArrangeAsync("00:00:00", "00:01:00");
        var other = await ArrangeAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        await ReadMessageAsync(AssignAsync(today, null, a.ShiftTypeId));
        await ReadMessageAsync(Client.PostAsJsonAsync("api/PublishedSchedule", new { startDate = today, endDate = today, positionId = a.PositionId }));
        await ReadMessageAsync(AssignAsync(Monday, null, a.ShiftTypeId));
        await OpenAsync(other, Monday);

        Assert.Empty(await GetOpenAsync(a.First));
        await AssertProblemAsync(
            await a.First.PostAsJsonAsync("api/OpenShifts/Take", Slot(a, today, "00:00:00", "00:01:00")), HttpStatusCode.Conflict, "почалася");
        await AssertProblemAsync(
            await a.First.PostAsJsonAsync("api/OpenShifts/Take", Slot(a, Monday, "00:00:00", "00:01:00")), HttpStatusCode.Conflict, "зайнято або прибрано");
        await AssertProblemAsync(await TakeAsync(a.First, other, Monday), HttpStatusCode.Conflict, "зайнято або прибрано");
    }

    [Fact]
    public async Task Last_place_goes_to_only_one_of_simultaneous_requests()
    {
        var a = await ArrangeAsync();
        var dates = Enumerable.Range(0, 5).Select(i => Monday.AddDays(i)).ToArray();
        await OpenAsync(a, dates);

        foreach (var date in dates)
        {
            var responses = await Task.WhenAll(
                TakeAsync(a.First, a, date), TakeAsync(a.Second, a, date), TakeAsync(a.First, a, date), TakeAsync(a.Second, a, date));

            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
            Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        }

        var published = await GetPublishedAsync(a);
        Assert.All(published, s => Assert.NotNull(s.EmployeeId));
        Assert.Equal(
            published.Select(s => (s.Date, s.EmployeeId)).Order(),
            (await GetScheduleAsync(a.PositionId)).Select(s => (s.Date, s.EmployeeId)).Order());
    }

    [Fact]
    public async Task Publication_announces_only_new_vacancies()
    {
        var a = await ArrangeAsync();
        var stranger = await ArrangeAsync();
        await OpenAsync(a, Monday);

        var item = Assert.Single(await GetNotificationsAsync(a.First));
        Assert.Equal("OpenShiftsPublished", item.Type);
        Assert.Contains($"відкриті зміни: 1 ({Monday:dd.MM.yyyy})", item.Message);
        Assert.Empty(await GetNotificationsAsync(stranger.First));

        await ReadMessageAsync(AssignAsync(Monday.AddDays(1), a.SecondId, a.ShiftTypeId));
        await PublishAsync(a.PositionId);
        Assert.Single(await GetNotificationsAsync(a.First));
    }

    private sealed record IdOnly(int Id);
}
