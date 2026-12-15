using System.Net;
using System.Net.Http.Json;
using SchedulingSystem.Application.DTOs.Employees;
using SchedulingSystem.Application.DTOs.ShiftTypes;

namespace SchedulingSystem.IntegrationTests;

public class CatalogApiTests(ApiFixture api) : ApiTestBase(api)
{
    [Fact]
    public async Task Position_names_are_unique_ignoring_case_in_ukrainian()
    {
        var name = ApiFixture.Unique("Їжак");
        await Api.CreatePositionAsync(name);

        await AssertProblemAsync(
            await Client.PostAsJsonAsync("api/Positions", new { name = name.ToUpperInvariant() }),
            HttpStatusCode.Conflict,
            "вже існує");
    }

    [Fact]
    public async Task Position_in_use_cannot_be_deleted()
    {
        int positionId = await Api.CreatePositionAsync();
        await Api.CreateEmployeeAsync(positionId);

        await AssertProblemAsync(
            await Client.DeleteAsync($"api/Positions/{positionId}"),
            HttpStatusCode.Conflict,
            "закріплені працівники");
    }

    [Fact]
    public async Task Employee_without_shifts_is_deleted_and_with_shifts_is_archived()
    {
        int positionId = await Api.CreatePositionAsync();
        int withoutShifts = await Api.CreateEmployeeAsync(positionId);
        int withShifts = await Api.CreateEmployeeAsync(positionId);
        int shiftTypeId = await Api.CreateShiftTypeAsync(positionId);
        await AssignAsync(Monday, withShifts, shiftTypeId);

        await Client.DeleteAsync($"api/Employees/{withoutShifts}");
        var archived = await ReadMessageAsync(await Client.DeleteAsync($"api/Employees/{withShifts}"));

        Assert.Contains("1 шт.", archived.Warning);
        var employees = await Client.GetFromJsonAsync<List<EmployeeDto>>("api/Employees");
        Assert.DoesNotContain(employees!, e => e.Id == withoutShifts);
        Assert.False(employees!.Single(e => e.Id == withShifts).IsActive);
    }

    [Fact]
    public async Task Staffing_norms_and_exceptions_are_saved_and_replaced()
    {
        int positionId = await Api.CreatePositionAsync();
        int id = await Api.CreateShiftTypeAsync(positionId);

        async Task<ShiftTypeDto> SaveAsync(int[] norms, params object[] exceptions)
        {
            var response = await Client.PutAsJsonAsync($"api/ShiftTypes/{id}", new
            {
                name = "Денна",
                shortCode = "Д",
                startTime = "08:00:00",
                endTime = "16:00:00",
                weekdayStaffCounts = norms,
                staffingExceptions = exceptions,
                positionId
            });
            response.EnsureSuccessStatusCode();
            return (await Client.GetFromJsonAsync<List<ShiftTypeDto>>("api/ShiftTypes"))!.Single(s => s.Id == id);
        }

        var first = await SaveAsync(
            [5, 4, 3, 2, 1, 0, 6],
            new { date = "2027-01-01", requiredStaffCount = 0, comment = "Новий рік" },
            new { date = "2027-01-02", requiredStaffCount = 9 });
        Assert.Equal([5, 4, 3, 2, 1, 0, 6], first.WeekdayStaffCounts);
        Assert.Equal(["Новий рік", null], first.StaffingExceptions.Select(e => e.Comment));

        var second = await SaveAsync([1, 1, 1, 1, 1, 0, 0], new { date = "2027-01-02", requiredStaffCount = 2 });
        Assert.Equal([1, 1, 1, 1, 1, 0, 0], second.WeekdayStaffCounts);
        Assert.Equal(2, Assert.Single(second.StaffingExceptions).RequiredStaffCount);
    }

    [Theory]
    [InlineData("08:00:00", "08:00:00", 7, "не можуть збігатися")]
    [InlineData("08:00:00", "16:00:00", 6, "семи днів")]
    public async Task Invalid_shift_type_is_rejected(string start, string end, int days, string message)
    {
        var response = await Client.PostAsJsonAsync("api/ShiftTypes", new
        {
            name = "Зміна",
            shortCode = "X",
            startTime = start,
            endTime = end,
            weekdayStaffCounts = Enumerable.Repeat(1, days),
            positionId = await Api.CreatePositionAsync()
        });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, message);
    }

    [Fact]
    public async Task Absence_with_unknown_type_is_rejected()
    {
        int employeeId = await Api.CreateEmployeeAsync(await Api.CreatePositionAsync());
        await AssertProblemAsync(
            await AddAbsenceAsync(employeeId, Monday, Monday, absenceTypeId: 999),
            HttpStatusCode.BadRequest,
            "з довідника");
    }

    [Fact]
    public async Task Simultaneous_overlapping_absences_save_only_one()
    {
        int employeeId = await Api.CreateEmployeeAsync(await Api.CreatePositionAsync());

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(i => AddAbsenceAsync(employeeId, Monday.AddDays(-i), Monday.AddDays(i))));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Missing_resource_returns_404() =>
        await AssertProblemAsync(await Client.DeleteAsync("api/Employees/999999"), HttpStatusCode.NotFound, "не знайдено");
}
