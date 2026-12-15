using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Schedule;

namespace SchedulingSystem.IntegrationTests;

[Collection(ApiCollection.Name)]
public abstract class ApiTestBase(ApiFixture api)
{
    /// <summary>Понеділок у майбутньому: перебудова не змінює минулих днів.</summary>
    protected static readonly DateOnly Monday = NextMonday(DateOnly.FromDateTime(DateTime.Today).AddDays(30));

    protected ApiFixture Api { get; } = api;
    protected HttpClient Client => Api.Client;

    protected static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string detailPart)
    {
        Assert.Equal(status, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains(detailPart, problem!.Detail);
    }

    protected static async Task<ActionMessageResponse> ReadMessageAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ActionMessageResponse>())!;
    }

    protected async Task<List<ShiftAssignmentDto>> GetScheduleAsync(int positionId) =>
        (await Client.GetFromJsonAsync<List<ShiftAssignmentDto>>($"api/ShiftAssignments?positionId={positionId}"))!;

    protected Task<HttpResponseMessage> AssignAsync(DateOnly date, int? employeeId, int shiftTypeId) =>
        Client.PostAsJsonAsync("api/ShiftAssignments/Assign", new { date, employeeId, shiftTypeId });

    protected Task<HttpResponseMessage> UpdateAsync(int id, DateOnly date, int? employeeId, int shiftTypeId) =>
        Client.PutAsJsonAsync($"api/ShiftAssignments/{id}", new { date, employeeId, shiftTypeId });

    protected Task<HttpResponseMessage> GenerateAsync(int positionId, DateOnly start, DateOnly end, bool rebuild = false) =>
        Client.PostAsJsonAsync("api/ShiftAssignments/Generate", new { startDate = start, endDate = end, positionId, rebuild });

    protected Task<HttpResponseMessage> ClearAsync(int positionId, DateOnly start, DateOnly end, bool includeManual = false) =>
        Client.DeleteAsync(
            $"api/ShiftAssignments/Range?startDate={start:yyyy-MM-dd}&endDate={end:yyyy-MM-dd}&positionId={positionId}&includeManual={includeManual}");

    protected Task<HttpResponseMessage> AddAbsenceAsync(int employeeId, DateOnly start, DateOnly end, int absenceTypeId = 1) =>
        Client.PostAsJsonAsync("api/EmployeeAvailabilities", new { employeeId, startDate = start, endDate = end, absenceTypeId });

    private static DateOnly NextMonday(DateOnly date)
    {
        while (date.DayOfWeek != DayOfWeek.Monday)
            date = date.AddDays(1);
        return date;
    }
}
