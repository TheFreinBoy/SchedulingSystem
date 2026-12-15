using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchedulingSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffingNorms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "shift_staffing_exceptions",
                columns: table => new
                {
                    shift_type_id = table.Column<int>(type: "integer", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    required_staff_count = table.Column<int>(type: "integer", nullable: false),
                    comment = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shift_staffing_exceptions", x => new { x.shift_type_id, x.date });
                    table.CheckConstraint("ck_shift_staffing_exceptions_count", "required_staff_count >= 0");
                    table.ForeignKey(
                        name: "fk_shift_staffing_exceptions_shift_types_shift_type_id",
                        column: x => x.shift_type_id,
                        principalTable: "shift_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "shift_staffing_norms",
                columns: table => new
                {
                    shift_type_id = table.Column<int>(type: "integer", nullable: false),
                    day_of_week = table.Column<short>(type: "smallint", nullable: false),
                    required_staff_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shift_staffing_norms", x => new { x.shift_type_id, x.day_of_week });
                    table.CheckConstraint("ck_shift_staffing_norms_count", "required_staff_count >= 0");
                    table.CheckConstraint("ck_shift_staffing_norms_day_of_week", "day_of_week BETWEEN 0 AND 6");
                    table.ForeignKey(
                        name: "fk_shift_staffing_norms_shift_types_shift_type_id",
                        column: x => x.shift_type_id,
                        principalTable: "shift_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Дотеперішня єдина норма діяла щодня, тож переноситься на всі сім днів.
            migrationBuilder.Sql("""
                INSERT INTO shift_staffing_norms (shift_type_id, day_of_week, required_staff_count)
                SELECT id, d, required_staff_count
                FROM shift_types CROSS JOIN generate_series(0, 6) AS d;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "ck_shift_types_required_staff_count",
                table: "shift_types");

            migrationBuilder.DropColumn(
                name: "required_staff_count",
                table: "shift_types");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "required_staff_count",
                table: "shift_types",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Стара схема має лише одне число, тому береться найбільша норма за тиждень.
            migrationBuilder.Sql("""
                UPDATE shift_types st
                SET required_staff_count = GREATEST(1, (
                    SELECT max(n.required_staff_count) FROM shift_staffing_norms n WHERE n.shift_type_id = st.id));
                ALTER TABLE shift_types ALTER COLUMN required_staff_count DROP DEFAULT;
                """);

            migrationBuilder.DropTable(
                name: "shift_staffing_exceptions");

            migrationBuilder.DropTable(
                name: "shift_staffing_norms");

            migrationBuilder.AddCheckConstraint(
                name: "ck_shift_types_required_staff_count",
                table: "shift_types",
                sql: "required_staff_count > 0");
        }
    }
}
