using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SchedulingSystem.Infrastructure.Persistence;

namespace SchedulingSystem.IntegrationTests;

public class MigrationTests
{
    private const string BeforeStrengthenSchema = "20261124173029_MakeShiftAssignmentEmployeeNullableAndConfigureRelations";

    private static ApplicationDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ApiFixture.BuildTestConnectionString())
            .Options);

    [Fact]
    public void Model_has_no_changes_without_a_migration()
    {
        using var context = CreateContext();
        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Legacy_data_survives_upgrade_and_downgrade()
    {
        await using var context = CreateContext();
        var migrator = context.GetService<IMigrator>();

        try
        {
            await migrator.MigrateAsync(BeforeStrengthenSchema);
            await context.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO "Positions" ("Id", "Name") VALUES (1, 'Менеджер');
                INSERT INTO "Employees" ("Id", "FirstName", "LastName", "Email", "MaxHoursPerWeek", "PositionId", "WorkDaysPattern", "OffDaysPattern", "IsActive", "Role", "PasswordHash")
                VALUES (1, 'Іван', 'Петренко', 'a@b.test', 40, 1, 0, 0, true, 'Admin', 'hash'),
                       (2, 'Олег', 'Кіщук', 'c@d.test', 40, 1, 2, 2, true, '', NULL);
                INSERT INTO "ShiftTypes" ("Id", "Name", "ShortCode", "StartTime", "EndTime", "RequiredStaffCount", "PositionId")
                VALUES (1, 'Нічна', 'Н', '22:00', '06:00', 3, 1);
                INSERT INTO "ShiftAssignments" ("Date", "EmployeeId", "ShiftTypeId", "Status")
                VALUES ('2026-01-01', 1, 1, 'Generated Auto'), ('2026-01-01', NULL, 1, 'Unassigned');
                INSERT INTO "EmployeeAvailabilities" ("EmployeeId", "StartDate", "EndDate", "Reason")
                VALUES (1, '2026-02-01', '2026-02-02', ' ЛІКАРНЯНИЙ '), (1, '2026-03-01', '2026-03-02', 'Весілля');
                """);

            await migrator.MigrateAsync();

            var absences = await context.EmployeeAvailabilities.Include(a => a.AbsenceType).OrderBy(a => a.StartDate).ToListAsync();
            Assert.Equal([("Лікарняний", null, "Approved"), ("Інше", "Весілля", "Approved")], absences.Select(a => (a.AbsenceType!.Name, a.Comment, a.Status)));

            var user = await context.Users.SingleAsync();
            Assert.Equal(("Admin", "hash", 1), (user.Role, user.PasswordHash, user.EmployeeId));

            var employee = await context.Employees.SingleAsync(e => e.Id == 1);
            Assert.Equal((5, 2), (employee.WorkDaysPattern, employee.OffDaysPattern));

            var assignments = await context.ShiftAssignments.OrderBy(a => a.Id).ToListAsync();
            Assert.Equal(["Generated", "Unassigned"], assignments.Select(a => a.Status));
            Assert.All(assignments, a => Assert.Equal((new TimeOnly(22, 0), new TimeOnly(6, 0)), (a.StartTime, a.EndTime)));

            Assert.Equal(Enumerable.Repeat(3, 7), await context.ShiftStaffingNorms.Select(n => n.RequiredStaffCount).ToListAsync());

            // Наявний графік бачили всі, тож після оновлення він вважається опублікованим.
            var published = await context.PublishedShifts.OrderBy(s => s.Id).ToListAsync();
            Assert.Equal(
                assignments.Select(a => (a.Date, a.EmployeeId, a.ShiftTypeId, a.StartTime, a.EndTime)),
                published.Select(s => (s.Date, s.EmployeeId, s.ShiftTypeId, s.StartTime, s.EndTime)));

            // Несхвалений запит не повинен стати чинною відсутністю у старій схемі.
            await context.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO employee_availabilities (employee_id, absence_type_id, start_date, end_date, status)
                VALUES (1, 1, '2026-04-01', '2026-04-02', 'Pending'), (1, 1, '2026-04-01', '2026-04-02', 'Rejected');
                """);

            await migrator.MigrateAsync(BeforeStrengthenSchema);

            Assert.Equal(
                ["Весілля", "Лікарняний"],
                await context.Database.SqlQueryRaw<string>("""SELECT "Reason" AS "Value" FROM "EmployeeAvailabilities" """)
                    .OrderBy(r => r).ToListAsync());
            Assert.Equal(3, await context.Database.SqlQueryRaw<int>("""SELECT "RequiredStaffCount" AS "Value" FROM "ShiftTypes" """).SingleAsync());
        }
        finally
        {
            await context.Database.EnsureDeletedAsync();
        }
    }
}
