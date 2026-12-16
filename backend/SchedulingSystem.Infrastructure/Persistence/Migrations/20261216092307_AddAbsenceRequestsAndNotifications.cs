using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SchedulingSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAbsenceRequestsAndNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "review_comment",
                table: "employee_availabilities",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "employee_availabilities",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Approved");

            // Наявні записи вже діяли, тому вважаються схваленими. Для нових стан завжди задає застосунок.
            // Відхилений запит не має займати дати, тому обмеження на перетин його не враховує.
            migrationBuilder.Sql("""
                ALTER TABLE employee_availabilities ALTER COLUMN status DROP DEFAULT;
                ALTER TABLE employee_availabilities DROP CONSTRAINT ex_employee_availabilities_no_overlap;
                ALTER TABLE employee_availabilities
                    ADD CONSTRAINT ex_employee_availabilities_no_overlap
                    EXCLUDE USING gist (employee_id WITH =, daterange(start_date, end_date, '[]') WITH &&)
                    WHERE (status <> 'Rejected');
                """);

            migrationBuilder.CreateTable(
                name: "notifications",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    message = table.Column<string>(type: "character varying(1200)", maxLength: 1200, nullable: false),
                    is_read = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notifications", x => x.id);
                    table.CheckConstraint("ck_notifications_type", "type IN ('SchedulePublished', 'AbsenceRequest', 'AbsenceDecision')");
                    table.ForeignKey(
                        name: "fk_notifications_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_employee_availabilities_status",
                table: "employee_availabilities",
                sql: "status IN ('Pending', 'Approved', 'Rejected')");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_user_id_id",
                table: "notifications",
                columns: new[] { "user_id", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // У попередній схемі кожен запис вважався чинним, тому несхвалені запити не можна залишати.
            migrationBuilder.Sql("""
                DELETE FROM employee_availabilities WHERE status <> 'Approved';
                ALTER TABLE employee_availabilities DROP CONSTRAINT ex_employee_availabilities_no_overlap;
                ALTER TABLE employee_availabilities
                    ADD CONSTRAINT ex_employee_availabilities_no_overlap
                    EXCLUDE USING gist (employee_id WITH =, daterange(start_date, end_date, '[]') WITH &&);
                """);

            migrationBuilder.DropTable(
                name: "notifications");

            migrationBuilder.DropCheckConstraint(
                name: "ck_employee_availabilities_status",
                table: "employee_availabilities");

            migrationBuilder.DropColumn(
                name: "review_comment",
                table: "employee_availabilities");

            migrationBuilder.DropColumn(
                name: "status",
                table: "employee_availabilities");
        }
    }
}
