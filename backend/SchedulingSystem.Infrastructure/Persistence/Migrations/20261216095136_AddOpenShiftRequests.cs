using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SchedulingSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOpenShiftRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_notifications_type",
                table: "notifications");

            migrationBuilder.CreateTable(
                name: "open_shift_requests",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    employee_id = table.Column<int>(type: "integer", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    shift_type_id = table.Column<int>(type: "integer", nullable: false),
                    start_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    end_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    review_comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_open_shift_requests", x => x.id);
                    table.CheckConstraint("ck_open_shift_requests_status", "status IN ('Pending', 'Approved', 'Rejected')");
                    table.CheckConstraint("ck_open_shift_requests_time", "start_time <> end_time");
                    table.ForeignKey(
                        name: "fk_open_shift_requests_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_open_shift_requests_shift_types_shift_type_id",
                        column: x => x.shift_type_id,
                        principalTable: "shift_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_notifications_type",
                table: "notifications",
                sql: "type IN ('SchedulePublished', 'AbsenceRequest', 'AbsenceDecision', 'OpenShiftsPublished', 'OpenShiftTaken', 'OpenShiftRequest', 'OpenShiftDecision')");

            migrationBuilder.CreateIndex(
                name: "ix_open_shift_requests_date_shift_type_id",
                table: "open_shift_requests",
                columns: new[] { "date", "shift_type_id" });

            migrationBuilder.CreateIndex(
                name: "ix_open_shift_requests_employee_id_date_shift_type_id_start_ti~",
                table: "open_shift_requests",
                columns: new[] { "employee_id", "date", "shift_type_id", "start_time", "end_time" },
                unique: true,
                filter: "status = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "ix_open_shift_requests_shift_type_id",
                table: "open_shift_requests",
                column: "shift_type_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "open_shift_requests");

            migrationBuilder.DropCheckConstraint(
                name: "ck_notifications_type",
                table: "notifications");

            // Попередня схема не знає цих типів сповіщень.
            migrationBuilder.Sql("DELETE FROM notifications WHERE type LIKE 'OpenShift%';");

            migrationBuilder.AddCheckConstraint(
                name: "ck_notifications_type",
                table: "notifications",
                sql: "type IN ('SchedulePublished', 'AbsenceRequest', 'AbsenceDecision')");
        }
    }
}
