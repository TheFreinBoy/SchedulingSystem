using Npgsql;

namespace SchedulingSystem.IntegrationTests;

/// <summary>База має відхиляти хибні дані, навіть якщо їх записують в обхід застосунку.</summary>
public class DatabaseConstraintTests(ApiFixture api) : ApiTestBase(api)
{
    private async Task AssertRejectedAsync(string sql, string constraint)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(() => Api.ExecuteSqlAsync(sql));
        Assert.Equal(constraint, exception.ConstraintName);
    }

    [Theory]
    [InlineData("max_hours_per_week = 169", "ck_employees_max_hours_per_week")]
    [InlineData("work_days_pattern = 0", "ck_employees_pattern")]
    [InlineData("last_name = '  '", "ck_employees_names")]
    [InlineData("email = 'invalid'", "ck_employees_email")]
    public async Task Invalid_employee_is_rejected(string change, string constraint)
    {
        int id = await Api.CreateEmployeeAsync(await Api.CreatePositionAsync());
        await AssertRejectedAsync($"UPDATE employees SET {change} WHERE id = {id}", constraint);
    }

    [Theory]
    [InlineData("status = 'Generated Auto'", "ck_shift_assignments_status")]
    [InlineData("employee_id = NULL", "ck_shift_assignments_status_employee")]
    [InlineData("end_time = start_time", "ck_shift_assignments_time")]
    public async Task Invalid_assignment_is_rejected(string change, string constraint)
    {
        int positionId = await Api.CreatePositionAsync();
        int employeeId = await Api.CreateEmployeeAsync(positionId);
        await AssignAsync(Monday, employeeId, await Api.CreateShiftTypeAsync(positionId));

        await AssertRejectedAsync($"UPDATE shift_assignments SET {change} WHERE employee_id = {employeeId}", constraint);
    }

    [Theory]
    [InlineData("Boss", "ck_users_role")]
    [InlineData("Employee", "ck_users_employee_link")]
    public async Task Invalid_user_is_rejected(string role, string constraint) =>
        await AssertRejectedAsync(
            $"INSERT INTO users (email, password_hash, role, is_active) VALUES ('a@b.test', 'hash', '{role}', true)",
            constraint);

    [Fact]
    public async Task Administrator_does_not_need_an_employee_record() =>
        Assert.Equal(1, await Api.ExecuteSqlAsync(
            "INSERT INTO users (email, password_hash, role, is_active) VALUES ('admin@b.test', 'hash', 'Admin', true)"));

    [Fact]
    public async Task Email_is_unique_ignoring_case()
    {
        int positionId = await Api.CreatePositionAsync();
        await Api.CreateEmployeeAsync(positionId, "Case.Test@example.test");
        int other = await Api.CreateEmployeeAsync(positionId);

        await AssertRejectedAsync(
            $"UPDATE employees SET email = 'case.test@EXAMPLE.test' WHERE id = {other}",
            "ux_employees_email_lower");
    }

    [Fact]
    public async Task Overlapping_absences_are_rejected()
    {
        int id = await Api.CreateEmployeeAsync(await Api.CreatePositionAsync());
        string Insert(string from, string to, string status = "Approved") =>
            $"INSERT INTO employee_availabilities (employee_id, absence_type_id, start_date, end_date, status) VALUES ({id}, 1, '{from}', '{to}', '{status}')";

        await Api.ExecuteSqlAsync(Insert("2027-01-01", "2027-01-10"));
        await Api.ExecuteSqlAsync(Insert("2027-01-11", "2027-01-12"));
        await AssertRejectedAsync(Insert("2027-01-10", "2027-01-10"), "ex_employee_availabilities_no_overlap");
        await AssertRejectedAsync(Insert("2027-01-10", "2027-01-10", "Pending"), "ex_employee_availabilities_no_overlap");
        await Api.ExecuteSqlAsync(Insert("2027-01-10", "2027-01-10", "Rejected"));
        await AssertRejectedAsync(Insert("2027-02-02", "2027-02-01"), "ck_employee_availabilities_dates");
        await AssertRejectedAsync(Insert("2027-02-01", "2027-02-01", "Unknown"), "ck_employee_availabilities_status");
    }
}
