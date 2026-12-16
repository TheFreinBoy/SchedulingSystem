using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SchedulingSystem.Application.DTOs.Auth;
using SchedulingSystem.Application.DTOs.Employees;

namespace SchedulingSystem.IntegrationTests;

public class AuthTests(ApiFixture api) : ApiTestBase(api)
{
    private const string Password = "Employee-Pass-1";

    private async Task<(int Id, string Email)> ArrangeEmployeeAsync()
    {
        int id = await Api.CreateEmployeeAsync(await Api.CreatePositionAsync());
        return (id, (await GetEmployeeAsync(id)).Email);
    }

    private async Task<EmployeeDto> GetEmployeeAsync(int id) =>
        (await Client.GetFromJsonAsync<List<EmployeeDto>>("api/Employees"))!.Single(e => e.Id == id);

    private Task<HttpResponseMessage> PostLoginAsync(string? email, string? password) =>
        Api.CreateClient().PostAsJsonAsync("api/Auth/Login", new { email, password });

    /// <summary>Усі маршрути API, знайдені автоматично: новий незахищений ендпоінт одразу зламає тест.</summary>
    private IEnumerable<(HttpMethod Method, string Path, RouteEndpoint Endpoint)> AllEndpoints() =>
        Api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() != null)
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods
                .Select(m => (HttpMethod.Parse(m), e.RoutePattern.RawText!.Replace("{id:int}", "999999"), e)));

    private static HttpRequestMessage Request(HttpMethod method, string path) =>
        new(method, path) { Content = method == HttpMethod.Get ? null : new StringContent("{}", Encoding.UTF8, "application/json") };

    [Fact]
    public async Task Every_endpoint_except_login_requires_authentication()
    {
        var endpoints = AllEndpoints().Where(e => e.Endpoint.Metadata.GetMetadata<IAllowAnonymous>() == null).ToList();
        Assert.True(endpoints.Count > 20);
        Assert.Equal("api/Auth/Login", Assert.Single(AllEndpoints().Except(endpoints)).Path);

        foreach (var (method, path, _) in endpoints)
        {
            var response = await Api.CreateClient().SendAsync(Request(method, path));
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {path}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task Employee_can_only_use_allowed_endpoints()
    {
        var (id, _) = await ArrangeEmployeeAsync();
        var employee = await Api.CreateEmployeeClientAsync(id);

        string[] allowed =
        [
            "GET api/Auth/Me", "POST api/Auth/ChangePassword", "POST api/Auth/Login",
            "GET api/PublishedSchedule", "GET api/Positions", "GET api/AbsenceTypes",
            "GET api/EmployeeAvailabilities", "POST api/EmployeeAvailabilities",
            "PUT api/EmployeeAvailabilities/999999", "DELETE api/EmployeeAvailabilities/999999",
            "GET api/OpenShifts", "POST api/OpenShifts/Take", "DELETE api/OpenShifts/Requests/999999",
            "GET api/MySchedule", "GET api/Notifications", "POST api/Notifications/Read"
        ];

        foreach (var (method, path, _) in AllEndpoints().Where(e => !allowed.Contains($"{e.Method} {e.Path}")))
        {
            var response = await employee.SendAsync(Request(method, path));
            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{method} {path}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task Temporary_password_only_allows_changing_it()
    {
        var (id, _) = await ArrangeEmployeeAsync();
        Assert.Equal(AccountStatuses.None, (await GetEmployeeAsync(id)).AccountStatus);

        var credentials = await Api.GrantAccessAsync(id);
        Assert.Equal(AccountStatuses.Pending, (await GetEmployeeAsync(id)).AccountStatus);

        var login = await Api.LoginAsync(credentials.Email, credentials.TemporaryPassword);
        Assert.True(login.User.MustChangePassword);

        var client = Api.CreateClientWithToken(login.Token);
        await AssertProblemAsync(await client.GetAsync("api/PublishedSchedule"), HttpStatusCode.Forbidden, "тимчасовий пароль");

        var employee = await Api.SignInWithNewPasswordAsync(credentials.Email, credentials.TemporaryPassword, Password);
        Assert.Equal(HttpStatusCode.OK, (await employee.GetAsync("api/PublishedSchedule")).StatusCode);
        Assert.Equal(AccountStatuses.Active, (await GetEmployeeAsync(id)).AccountStatus);

        // Старий токен і тимчасовий пароль більше не діють.
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("api/Auth/Me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostLoginAsync(credentials.Email, credentials.TemporaryPassword)).StatusCode);
    }

    [Fact]
    public async Task Profile_describes_the_signed_in_employee()
    {
        var (id, email) = await ArrangeEmployeeAsync();
        var employee = await Api.CreateEmployeeClientAsync(id);

        var profile = await employee.GetFromJsonAsync<UserProfileDto>("api/Auth/Me");

        Assert.Equal((email, "Employee", (int?)id, false), (profile!.Email, profile.Role, profile.EmployeeId, profile.MustChangePassword));
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_look_the_same()
    {
        var wrongPassword = await PostLoginAsync(ApiFixture.AdminEmail, "wrong-password");
        var unknownEmail = await PostLoginAsync("nobody@example.test", "wrong-password");

        await AssertProblemAsync(wrongPassword, HttpStatusCode.Unauthorized, "Неправильний Email або пароль.");
        await AssertProblemAsync(unknownEmail, HttpStatusCode.Unauthorized, "Неправильний Email або пароль.");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("a@b.test", null)]
    public async Task Incomplete_login_is_rejected_without_a_server_error(string? email, string? password) =>
        Assert.True((int)(await PostLoginAsync(email, password)).StatusCode is 400 or 401);

    [Fact]
    public async Task Very_long_password_is_rejected() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostLoginAsync(ApiFixture.AdminEmail, new string('a', 100_000))).StatusCode);

    [Fact]
    public async Task Email_is_not_case_sensitive()
    {
        var (id, email) = await ArrangeEmployeeAsync();
        await Api.CreateEmployeeClientAsync(id, Password);
        Assert.Equal(HttpStatusCode.OK, (await PostLoginAsync($" {email.ToUpperInvariant()} ", Password)).StatusCode);
    }

    [Theory]
    [InlineData("wrong-password", "New-Password-1", "Поточний пароль")]
    [InlineData(Password, "short", "щонайменше")]
    [InlineData(Password, Password, "відрізнятися")]
    public async Task Invalid_password_change_is_rejected(string current, string next, string message)
    {
        var (id, _) = await ArrangeEmployeeAsync();
        var employee = await Api.CreateEmployeeClientAsync(id, Password);

        await AssertProblemAsync(
            await employee.PostAsJsonAsync("api/Auth/ChangePassword", new { currentPassword = current, newPassword = next }),
            HttpStatusCode.BadRequest,
            message);
        Assert.Equal(HttpStatusCode.OK, (await employee.GetAsync("api/Auth/Me")).StatusCode);
    }

    [Fact]
    public async Task Revoked_access_stops_working_immediately_and_can_be_restored()
    {
        var (id, email) = await ArrangeEmployeeAsync();
        var employee = await Api.CreateEmployeeClientAsync(id, Password);

        await ReadMessageAsync(await Client.DeleteAsync($"api/Employees/{id}/Account"));

        Assert.Equal(HttpStatusCode.Unauthorized, (await employee.GetAsync("api/PublishedSchedule")).StatusCode);
        await AssertProblemAsync(await PostLoginAsync(email, Password), HttpStatusCode.Forbidden, "закрито");
        Assert.Equal(AccountStatuses.Blocked, (await GetEmployeeAsync(id)).AccountStatus);

        var restored = await Api.CreateEmployeeClientAsync(id);
        Assert.Equal(HttpStatusCode.OK, (await restored.GetAsync("api/PublishedSchedule")).StatusCode);
    }

    [Fact]
    public async Task Archived_employee_loses_access()
    {
        int positionId = await Api.CreatePositionAsync();
        int id = await Api.CreateEmployeeAsync(positionId);
        await AssignAsync(Monday, id, await Api.CreateShiftTypeAsync(positionId));
        var employee = await Api.CreateEmployeeClientAsync(id);

        await ReadMessageAsync(await Client.DeleteAsync($"api/Employees/{id}"));

        Assert.Equal(HttpStatusCode.Unauthorized, (await employee.GetAsync("api/Auth/Me")).StatusCode);
        await AssertProblemAsync(
            await Client.PostAsync($"api/Employees/{id}/Account", null), HttpStatusCode.BadRequest, "в архіві");
    }

    [Fact]
    public async Task Employee_with_an_account_can_be_deleted()
    {
        var (id, email) = await ArrangeEmployeeAsync();
        await Api.CreateEmployeeClientAsync(id, Password);

        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync($"api/Employees/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostLoginAsync(email, Password)).StatusCode);
    }

    [Fact]
    public async Task Login_follows_the_changed_employee_email()
    {
        var (id, email) = await ArrangeEmployeeAsync();
        await Api.CreateEmployeeClientAsync(id, Password);
        var dto = await GetEmployeeAsync(id);

        (await Client.PutAsJsonAsync($"api/Employees/{id}", dto with { Email = $"new-{email}" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await PostLoginAsync($"new-{email}", Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostLoginAsync(email, Password)).StatusCode);

        await AssertProblemAsync(
            await Client.PutAsJsonAsync($"api/Employees/{id}", dto with { Email = ApiFixture.AdminEmail }),
            HttpStatusCode.Conflict,
            "Обліковий запис");
    }

    [Fact]
    public async Task Forged_token_is_rejected()
    {
        var (id, _) = await ArrangeEmployeeAsync();
        var credentials = await Api.GrantAccessAsync(id);
        var parts = (await Api.LoginAsync(credentials.Email, credentials.TemporaryPassword)).Token.Split('.');

        var payload = Encoding.UTF8.GetString(Convert.FromBase64String(
            parts[1].Replace('-', '+').Replace('_', '/').PadRight((parts[1].Length + 3) / 4 * 4, '=')));
        string Encode(string json) => Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var forged = Encode(payload.Replace("\"Employee\"", "\"Admin\""));
        var unsigned = Encode("""{"alg":"none","typ":"JWT"}""");

        foreach (var token in new[] { $"{parts[0]}.{forged}.{parts[2]}", $"{unsigned}.{forged}." })
            Assert.Equal(HttpStatusCode.Unauthorized, (await Api.CreateClientWithToken(token).GetAsync("api/Employees")).StatusCode);
    }

    [Fact]
    public async Task Login_attempts_are_limited()
    {
        await using var limited = Api.WithWebHostBuilder(b => b.UseSetting("Auth:LoginAttemptsPerMinute", "3"));
        var client = limited.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (int i = 0; i < 4; i++)
            statuses.Add((await client.PostAsJsonAsync("api/Auth/Login", new { email = "x@y.test", password = "wrong" })).StatusCode);

        Assert.Equal([.. Enumerable.Repeat(HttpStatusCode.Unauthorized, 3), HttpStatusCode.TooManyRequests], statuses);
    }

    // --- Самообслуговування: працівник працює лише зі своїми відсутностями

    [Fact]
    public async Task Employee_manages_only_own_absences()
    {
        int positionId = await Api.CreatePositionAsync();
        int own = await Api.CreateEmployeeAsync(positionId);
        int other = await Api.CreateEmployeeAsync(positionId);
        await AddAbsenceAsync(other, Monday, Monday);
        int foreignId = (await Client.GetFromJsonAsync<List<IdOnly>>($"api/EmployeeAvailabilities?employeeId={other}"))!.Single().Id;
        var employee = await Api.CreateEmployeeClientAsync(own);

        object Absence(int employeeId) => new { employeeId, startDate = Monday, endDate = Monday.AddDays(1), absenceTypeId = 1 };

        // Свої записи: повний цикл.
        await ReadMessageAsync(await employee.PostAsJsonAsync("api/EmployeeAvailabilities", Absence(own)));
        var visible = await employee.GetFromJsonAsync<List<IdOnly>>($"api/EmployeeAvailabilities?employeeId={other}");
        int ownId = Assert.Single(visible!).Id;
        Assert.NotEqual(foreignId, ownId);
        await ReadMessageAsync(await employee.PutAsJsonAsync($"api/EmployeeAvailabilities/{ownId}", Absence(own)));

        // Чужі записи недоступні жодним шляхом.
        HttpResponseMessage[] attempts =
        [
            await employee.PostAsJsonAsync("api/EmployeeAvailabilities", Absence(other)),
            await employee.PutAsJsonAsync($"api/EmployeeAvailabilities/{foreignId}", Absence(own)),
            await employee.PutAsJsonAsync($"api/EmployeeAvailabilities/{ownId}", Absence(other)),
            await employee.DeleteAsync($"api/EmployeeAvailabilities/{foreignId}")
        ];
        foreach (var attempt in attempts)
            await AssertProblemAsync(attempt, HttpStatusCode.Forbidden, "лише власні");

        await ReadMessageAsync(await employee.DeleteAsync($"api/EmployeeAvailabilities/{ownId}"));
    }

    private sealed record IdOnly(int Id);
}
