using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SchedulingSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StrengthenSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeAvailabilities_Employees_EmployeeId",
                table: "EmployeeAvailabilities");

            migrationBuilder.DropForeignKey(
                name: "FK_Employees_Positions_PositionId",
                table: "Employees");

            migrationBuilder.DropForeignKey(
                name: "FK_ShiftAssignments_Employees_EmployeeId",
                table: "ShiftAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_ShiftAssignments_ShiftTypes_ShiftTypeId",
                table: "ShiftAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_ShiftTypes_Positions_PositionId",
                table: "ShiftTypes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Positions",
                table: "Positions");

            migrationBuilder.DropIndex(
                name: "IX_Positions_Name",
                table: "Positions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Employees",
                table: "Employees");

            migrationBuilder.DropIndex(
                name: "IX_Employees_Email",
                table: "Employees");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ShiftTypes",
                table: "ShiftTypes");

            migrationBuilder.DropIndex(
                name: "IX_ShiftTypes_PositionId",
                table: "ShiftTypes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ShiftAssignments",
                table: "ShiftAssignments");

            migrationBuilder.DropIndex(
                name: "IX_ShiftAssignments_EmployeeId_Date",
                table: "ShiftAssignments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_EmployeeAvailabilities",
                table: "EmployeeAvailabilities");

            migrationBuilder.RenameTable(
                name: "Positions",
                newName: "positions");

            migrationBuilder.RenameTable(
                name: "Employees",
                newName: "employees");

            migrationBuilder.RenameTable(
                name: "ShiftTypes",
                newName: "shift_types");

            migrationBuilder.RenameTable(
                name: "ShiftAssignments",
                newName: "shift_assignments");

            migrationBuilder.RenameTable(
                name: "EmployeeAvailabilities",
                newName: "employee_availabilities");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "positions",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "positions",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "Email",
                table: "employees",
                newName: "email");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "employees",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "WorkDaysPattern",
                table: "employees",
                newName: "work_days_pattern");

            migrationBuilder.RenameColumn(
                name: "PositionId",
                table: "employees",
                newName: "position_id");

            migrationBuilder.RenameColumn(
                name: "OffDaysPattern",
                table: "employees",
                newName: "off_days_pattern");

            migrationBuilder.RenameColumn(
                name: "MiddleName",
                table: "employees",
                newName: "middle_name");

            migrationBuilder.RenameColumn(
                name: "MaxHoursPerWeek",
                table: "employees",
                newName: "max_hours_per_week");

            migrationBuilder.RenameColumn(
                name: "LastName",
                table: "employees",
                newName: "last_name");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "employees",
                newName: "is_active");

            migrationBuilder.RenameColumn(
                name: "FirstName",
                table: "employees",
                newName: "first_name");

            migrationBuilder.RenameIndex(
                name: "IX_Employees_PositionId",
                table: "employees",
                newName: "ix_employees_position_id");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "shift_types",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "shift_types",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "StartTime",
                table: "shift_types",
                newName: "start_time");

            migrationBuilder.RenameColumn(
                name: "ShortCode",
                table: "shift_types",
                newName: "short_code");

            migrationBuilder.RenameColumn(
                name: "RequiredStaffCount",
                table: "shift_types",
                newName: "required_staff_count");

            migrationBuilder.RenameColumn(
                name: "PositionId",
                table: "shift_types",
                newName: "position_id");

            migrationBuilder.RenameColumn(
                name: "EndTime",
                table: "shift_types",
                newName: "end_time");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "shift_assignments",
                newName: "status");

            migrationBuilder.RenameColumn(
                name: "Date",
                table: "shift_assignments",
                newName: "date");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "shift_assignments",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "ShiftTypeId",
                table: "shift_assignments",
                newName: "shift_type_id");

            migrationBuilder.RenameColumn(
                name: "EmployeeId",
                table: "shift_assignments",
                newName: "employee_id");

            migrationBuilder.RenameIndex(
                name: "IX_ShiftAssignments_ShiftTypeId",
                table: "shift_assignments",
                newName: "ix_shift_assignments_shift_type_id");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "employee_availabilities",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "StartDate",
                table: "employee_availabilities",
                newName: "start_date");

            migrationBuilder.RenameColumn(
                name: "EndDate",
                table: "employee_availabilities",
                newName: "end_date");

            migrationBuilder.RenameColumn(
                name: "EmployeeId",
                table: "employee_availabilities",
                newName: "employee_id");

            migrationBuilder.RenameIndex(
                name: "IX_EmployeeAvailabilities_EmployeeId_StartDate_EndDate",
                table: "employee_availabilities",
                newName: "ix_employee_availabilities_employee_id_start_date_end_date");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "positions",
                type: "character varying(100)",
                maxLength: 100,
                collation: "uk-x-icu",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                table: "positions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "positions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AlterColumn<string>(
                name: "email",
                table: "employees",
                type: "character varying(254)",
                maxLength: 254,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "middle_name",
                table: "employees",
                type: "character varying(100)",
                maxLength: 100,
                collation: "uk-x-icu",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "last_name",
                table: "employees",
                type: "character varying(100)",
                maxLength: 100,
                collation: "uk-x-icu",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "first_name",
                table: "employees",
                type: "character varying(100)",
                maxLength: 100,
                collation: "uk-x-icu",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                table: "employees",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "employees",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "shift_types",
                type: "character varying(100)",
                maxLength: 100,
                collation: "uk-x-icu",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "start_time",
                table: "shift_types",
                type: "time without time zone",
                nullable: false,
                oldClrType: typeof(TimeSpan),
                oldType: "interval");

            migrationBuilder.AlterColumn<string>(
                name: "short_code",
                table: "shift_types",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "end_time",
                table: "shift_types",
                type: "time without time zone",
                nullable: false,
                oldClrType: typeof(TimeSpan),
                oldType: "interval");

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                table: "shift_types",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "shift_types",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "shift_assignments",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                table: "shift_assignments",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<TimeOnly>(
                name: "end_time",
                table: "shift_assignments",
                type: "time without time zone",
                nullable: false,
                defaultValue: new TimeOnly(0, 0, 0));

            migrationBuilder.AddColumn<TimeOnly>(
                name: "start_time",
                table: "shift_assignments",
                type: "time without time zone",
                nullable: false,
                defaultValue: new TimeOnly(0, 0, 0));

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "shift_assignments",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<int>(
                name: "absence_type_id",
                table: "employee_availabilities",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "comment",
                table: "employee_availabilities",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                table: "employee_availabilities",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "employee_availabilities",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddPrimaryKey(
                name: "pk_positions",
                table: "positions",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_employees",
                table: "employees",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_shift_types",
                table: "shift_types",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_shift_assignments",
                table: "shift_assignments",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_employee_availabilities",
                table: "employee_availabilities",
                column: "id");

            migrationBuilder.CreateTable(
                name: "absence_types",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "uk-x-icu"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_absence_types", x => x.id);
                    table.CheckConstraint("ck_absence_types_name", "btrim(name) <> ''");
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    employee_id = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_email", "position('@' in email) > 1");
                    table.CheckConstraint("ck_users_employee_link", "role <> 'Employee' OR employee_id IS NOT NULL");
                    table.CheckConstraint("ck_users_password_hash", "password_hash <> ''");
                    table.CheckConstraint("ck_users_role", "role IN ('Admin', 'Employee')");
                    table.ForeignKey(
                        name: "fk_users_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_positions_name",
                table: "positions",
                sql: "btrim(name) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_employees_email",
                table: "employees",
                sql: "position('@' in email) > 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_employees_max_hours_per_week",
                table: "employees",
                sql: "max_hours_per_week BETWEEN 1 AND 168");

            migrationBuilder.AddCheckConstraint(
                name: "ck_employees_names",
                table: "employees",
                sql: "btrim(first_name) <> '' AND btrim(last_name) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_employees_pattern",
                table: "employees",
                sql: "work_days_pattern > 0 AND off_days_pattern > 0");

            // Перенесення наявних даних до нової структури.
            migrationBuilder.Sql("""
                INSERT INTO absence_types (name) VALUES
                    ('Відпустка'), ('Лікарняний'), ('Відгул'), ('Особисті обставини'), ('Інше');

                -- Відома причина стає посиланням на довідник, довільний текст зберігається в коментарі.
                UPDATE employee_availabilities a
                SET absence_type_id = t.id
                FROM absence_types t
                WHERE lower(btrim(a."Reason") COLLATE "uk-x-icu") = lower(t.name);

                UPDATE employee_availabilities
                SET absence_type_id = (SELECT id FROM absence_types WHERE name = 'Інше'),
                    comment = NULLIF(left(btrim("Reason"), 500), '')
                WHERE absence_type_id = 0;

                -- Облікові записи створюються лише для працівників, які вже мали пароль.
                INSERT INTO users (email, password_hash, role, is_active, employee_id)
                SELECT email, "PasswordHash", CASE WHEN "Role" = 'Admin' THEN 'Admin' ELSE 'Employee' END, is_active, id
                FROM employees
                WHERE "PasswordHash" <> '';

                -- Наявні призначення фіксують поточний час свого типу зміни.
                UPDATE shift_assignments sa
                SET start_time = st.start_time, end_time = st.end_time
                FROM shift_types st
                WHERE st.id = sa.shift_type_id;

                -- Застарілі статуси (зокрема 'Generated Auto') зводяться до чинних.
                UPDATE shift_assignments
                SET status = CASE
                    WHEN employee_id IS NULL THEN 'Unassigned'
                    WHEN status = 'Manual' THEN 'Manual'
                    ELSE 'Generated'
                END;

                -- Нульові шаблони лишилися від старих значень за замовчуванням, код трактував їх як 5/2.
                UPDATE employees SET work_days_pattern = 5 WHERE work_days_pattern <= 0;
                UPDATE employees SET off_days_pattern = 2 WHERE off_days_pattern <= 0;

                -- Хибні значення за замовчуванням більше не потрібні: їх задає застосунок.
                ALTER TABLE employees
                    ALTER COLUMN is_active DROP DEFAULT,
                    ALTER COLUMN work_days_pattern DROP DEFAULT,
                    ALTER COLUMN off_days_pattern DROP DEFAULT;
                ALTER TABLE shift_types ALTER COLUMN short_code DROP DEFAULT;
                ALTER TABLE shift_assignments
                    ALTER COLUMN start_time DROP DEFAULT,
                    ALTER COLUMN end_time DROP DEFAULT;
                ALTER TABLE employee_availabilities ALTER COLUMN absence_type_id DROP DEFAULT;
                """);

            migrationBuilder.DropColumn(
                name: "PasswordHash",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "Reason",
                table: "employee_availabilities");

            migrationBuilder.CreateIndex(
                name: "ix_shift_types_position_id_short_code",
                table: "shift_types",
                columns: new[] { "position_id", "short_code" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_shift_types_name",
                table: "shift_types",
                sql: "btrim(name) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_shift_types_required_staff_count",
                table: "shift_types",
                sql: "required_staff_count > 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_shift_types_short_code",
                table: "shift_types",
                sql: "btrim(short_code) <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "ck_shift_types_time",
                table: "shift_types",
                sql: "start_time <> end_time");

            migrationBuilder.CreateIndex(
                name: "ix_shift_assignments_date_shift_type_id",
                table: "shift_assignments",
                columns: new[] { "date", "shift_type_id" });

            migrationBuilder.CreateIndex(
                name: "ix_shift_assignments_employee_id_date",
                table: "shift_assignments",
                columns: new[] { "employee_id", "date" },
                unique: true,
                filter: "employee_id IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_shift_assignments_status",
                table: "shift_assignments",
                sql: "status IN ('Unassigned', 'Generated', 'Manual')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_shift_assignments_status_employee",
                table: "shift_assignments",
                sql: "(status = 'Unassigned') = (employee_id IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_shift_assignments_time",
                table: "shift_assignments",
                sql: "start_time <> end_time");

            migrationBuilder.CreateIndex(
                name: "ix_employee_availabilities_absence_type_id",
                table: "employee_availabilities",
                column: "absence_type_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_employee_availabilities_dates",
                table: "employee_availabilities",
                sql: "end_date >= start_date");

            migrationBuilder.CreateIndex(
                name: "ix_users_employee_id",
                table: "users",
                column: "employee_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_employee_availabilities_absence_types_absence_type_id",
                table: "employee_availabilities",
                column: "absence_type_id",
                principalTable: "absence_types",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_employee_availabilities_employees_employee_id",
                table: "employee_availabilities",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_employees_positions_position_id",
                table: "employees",
                column: "position_id",
                principalTable: "positions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shift_assignments_employees_employee_id",
                table: "shift_assignments",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shift_assignments_shift_types_shift_type_id",
                table: "shift_assignments",
                column: "shift_type_id",
                principalTable: "shift_types",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shift_types_positions_position_id",
                table: "shift_types",
                column: "position_id",
                principalTable: "positions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Індекси за виразом та EXCLUDE-обмеження, які EF Core не описує в моделі.
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX ux_positions_name_lower ON positions (lower(name));
                CREATE UNIQUE INDEX ux_employees_email_lower ON employees (lower(email));
                CREATE UNIQUE INDEX ux_users_email_lower ON users (lower(email));
                CREATE UNIQUE INDEX ux_absence_types_name_lower ON absence_types (lower(name));

                ALTER TABLE employee_availabilities
                    ADD CONSTRAINT ex_employee_availabilities_no_overlap
                    EXCLUDE USING gist (employee_id WITH =, daterange(start_date, end_date, '[]') WITH &&);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE employee_availabilities DROP CONSTRAINT ex_employee_availabilities_no_overlap;
                DROP INDEX ux_positions_name_lower;
                DROP INDEX ux_employees_email_lower;
                """);

            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                table: "employees",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "employees",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "employee_availabilities",
                type: "text",
                nullable: false,
                defaultValue: "");

            // Повернення даних до попередньої структури перед видаленням нових таблиць.
            // Облікові записи без працівника у старій схемі зберігати ніде.
            migrationBuilder.Sql("""
                UPDATE employee_availabilities a
                SET "Reason" = CASE
                    WHEN t.name = 'Інше' AND a.comment IS NOT NULL THEN a.comment
                    WHEN a.comment IS NOT NULL THEN t.name || ': ' || a.comment
                    ELSE t.name
                END
                FROM absence_types t
                WHERE t.id = a.absence_type_id;

                UPDATE employees SET "Role" = 'Employee';

                UPDATE employees e
                SET "Role" = u.role, "PasswordHash" = u.password_hash
                FROM users u
                WHERE u.employee_id = e.id;
                """);

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropForeignKey(
                name: "fk_employee_availabilities_absence_types_absence_type_id",
                table: "employee_availabilities");

            migrationBuilder.DropTable(
                name: "absence_types");

            migrationBuilder.DropForeignKey(
                name: "fk_employee_availabilities_employees_employee_id",
                table: "employee_availabilities");

            migrationBuilder.DropForeignKey(
                name: "fk_employees_positions_position_id",
                table: "employees");

            migrationBuilder.DropForeignKey(
                name: "fk_shift_assignments_employees_employee_id",
                table: "shift_assignments");

            migrationBuilder.DropForeignKey(
                name: "fk_shift_assignments_shift_types_shift_type_id",
                table: "shift_assignments");

            migrationBuilder.DropForeignKey(
                name: "fk_shift_types_positions_position_id",
                table: "shift_types");

            migrationBuilder.DropPrimaryKey(
                name: "pk_positions",
                table: "positions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_positions_name",
                table: "positions");

            migrationBuilder.DropPrimaryKey(
                name: "pk_employees",
                table: "employees");

            migrationBuilder.DropCheckConstraint(
                name: "ck_employees_email",
                table: "employees");

            migrationBuilder.DropCheckConstraint(
                name: "ck_employees_max_hours_per_week",
                table: "employees");

            migrationBuilder.DropCheckConstraint(
                name: "ck_employees_names",
                table: "employees");

            migrationBuilder.DropCheckConstraint(
                name: "ck_employees_pattern",
                table: "employees");

            migrationBuilder.DropPrimaryKey(
                name: "pk_shift_types",
                table: "shift_types");

            migrationBuilder.DropIndex(
                name: "ix_shift_types_position_id_short_code",
                table: "shift_types");

            migrationBuilder.DropCheckConstraint(
                name: "ck_shift_types_name",
                table: "shift_types");

            migrationBuilder.DropCheckConstraint(
                name: "ck_shift_types_required_staff_count",
                table: "shift_types");

            migrationBuilder.DropCheckConstraint(
                name: "ck_shift_types_short_code",
                table: "shift_types");

            migrationBuilder.DropCheckConstraint(
                name: "ck_shift_types_time",
                table: "shift_types");

            migrationBuilder.DropPrimaryKey(
                name: "pk_shift_assignments",
                table: "shift_assignments");

            migrationBuilder.DropIndex(
                name: "ix_shift_assignments_date_shift_type_id",
                table: "shift_assignments");

            migrationBuilder.DropIndex(
                name: "ix_shift_assignments_employee_id_date",
                table: "shift_assignments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_shift_assignments_status",
                table: "shift_assignments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_shift_assignments_status_employee",
                table: "shift_assignments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_shift_assignments_time",
                table: "shift_assignments");

            migrationBuilder.DropPrimaryKey(
                name: "pk_employee_availabilities",
                table: "employee_availabilities");

            migrationBuilder.DropIndex(
                name: "ix_employee_availabilities_absence_type_id",
                table: "employee_availabilities");

            migrationBuilder.DropCheckConstraint(
                name: "ck_employee_availabilities_dates",
                table: "employee_availabilities");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "positions");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "positions");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "shift_types");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "shift_types");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "shift_assignments");

            migrationBuilder.DropColumn(
                name: "end_time",
                table: "shift_assignments");

            migrationBuilder.DropColumn(
                name: "start_time",
                table: "shift_assignments");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "shift_assignments");

            migrationBuilder.DropColumn(
                name: "absence_type_id",
                table: "employee_availabilities");

            migrationBuilder.DropColumn(
                name: "comment",
                table: "employee_availabilities");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "employee_availabilities");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "employee_availabilities");

            migrationBuilder.RenameTable(
                name: "positions",
                newName: "Positions");

            migrationBuilder.RenameTable(
                name: "employees",
                newName: "Employees");

            migrationBuilder.RenameTable(
                name: "shift_types",
                newName: "ShiftTypes");

            migrationBuilder.RenameTable(
                name: "shift_assignments",
                newName: "ShiftAssignments");

            migrationBuilder.RenameTable(
                name: "employee_availabilities",
                newName: "EmployeeAvailabilities");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "Positions",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "Positions",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "email",
                table: "Employees",
                newName: "Email");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "Employees",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "work_days_pattern",
                table: "Employees",
                newName: "WorkDaysPattern");

            migrationBuilder.RenameColumn(
                name: "position_id",
                table: "Employees",
                newName: "PositionId");

            migrationBuilder.RenameColumn(
                name: "off_days_pattern",
                table: "Employees",
                newName: "OffDaysPattern");

            migrationBuilder.RenameColumn(
                name: "middle_name",
                table: "Employees",
                newName: "MiddleName");

            migrationBuilder.RenameColumn(
                name: "max_hours_per_week",
                table: "Employees",
                newName: "MaxHoursPerWeek");

            migrationBuilder.RenameColumn(
                name: "last_name",
                table: "Employees",
                newName: "LastName");

            migrationBuilder.RenameColumn(
                name: "is_active",
                table: "Employees",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "first_name",
                table: "Employees",
                newName: "FirstName");

            migrationBuilder.RenameIndex(
                name: "ix_employees_position_id",
                table: "Employees",
                newName: "IX_Employees_PositionId");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "ShiftTypes",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "ShiftTypes",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "start_time",
                table: "ShiftTypes",
                newName: "StartTime");

            migrationBuilder.RenameColumn(
                name: "short_code",
                table: "ShiftTypes",
                newName: "ShortCode");

            migrationBuilder.RenameColumn(
                name: "required_staff_count",
                table: "ShiftTypes",
                newName: "RequiredStaffCount");

            migrationBuilder.RenameColumn(
                name: "position_id",
                table: "ShiftTypes",
                newName: "PositionId");

            migrationBuilder.RenameColumn(
                name: "end_time",
                table: "ShiftTypes",
                newName: "EndTime");

            migrationBuilder.RenameColumn(
                name: "status",
                table: "ShiftAssignments",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "date",
                table: "ShiftAssignments",
                newName: "Date");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "ShiftAssignments",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "shift_type_id",
                table: "ShiftAssignments",
                newName: "ShiftTypeId");

            migrationBuilder.RenameColumn(
                name: "employee_id",
                table: "ShiftAssignments",
                newName: "EmployeeId");

            migrationBuilder.RenameIndex(
                name: "ix_shift_assignments_shift_type_id",
                table: "ShiftAssignments",
                newName: "IX_ShiftAssignments_ShiftTypeId");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "EmployeeAvailabilities",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "start_date",
                table: "EmployeeAvailabilities",
                newName: "StartDate");

            migrationBuilder.RenameColumn(
                name: "end_date",
                table: "EmployeeAvailabilities",
                newName: "EndDate");

            migrationBuilder.RenameColumn(
                name: "employee_id",
                table: "EmployeeAvailabilities",
                newName: "EmployeeId");

            migrationBuilder.RenameIndex(
                name: "ix_employee_availabilities_employee_id_start_date_end_date",
                table: "EmployeeAvailabilities",
                newName: "IX_EmployeeAvailabilities_EmployeeId_StartDate_EndDate");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Positions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldCollation: "uk-x-icu");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Employees",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(254)",
                oldMaxLength: 254);

            migrationBuilder.AlterColumn<string>(
                name: "MiddleName",
                table: "Employees",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldCollation: "uk-x-icu",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                table: "Employees",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldCollation: "uk-x-icu");

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "Employees",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldCollation: "uk-x-icu");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "ShiftTypes",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldCollation: "uk-x-icu");

            migrationBuilder.AlterColumn<TimeSpan>(
                name: "StartTime",
                table: "ShiftTypes",
                type: "interval",
                nullable: false,
                oldClrType: typeof(TimeOnly),
                oldType: "time without time zone");

            migrationBuilder.AlterColumn<string>(
                name: "ShortCode",
                table: "ShiftTypes",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<TimeSpan>(
                name: "EndTime",
                table: "ShiftTypes",
                type: "interval",
                nullable: false,
                oldClrType: typeof(TimeOnly),
                oldType: "time without time zone");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "ShiftAssignments",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Positions",
                table: "Positions",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Employees",
                table: "Employees",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ShiftTypes",
                table: "ShiftTypes",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ShiftAssignments",
                table: "ShiftAssignments",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_EmployeeAvailabilities",
                table: "EmployeeAvailabilities",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Positions_Name",
                table: "Positions",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Employees_Email",
                table: "Employees",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShiftTypes_PositionId",
                table: "ShiftTypes",
                column: "PositionId");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftAssignments_EmployeeId_Date",
                table: "ShiftAssignments",
                columns: new[] { "EmployeeId", "Date" },
                unique: true,
                filter: "\"EmployeeId\" IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeAvailabilities_Employees_EmployeeId",
                table: "EmployeeAvailabilities",
                column: "EmployeeId",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Employees_Positions_PositionId",
                table: "Employees",
                column: "PositionId",
                principalTable: "Positions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ShiftAssignments_Employees_EmployeeId",
                table: "ShiftAssignments",
                column: "EmployeeId",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ShiftAssignments_ShiftTypes_ShiftTypeId",
                table: "ShiftAssignments",
                column: "ShiftTypeId",
                principalTable: "ShiftTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ShiftTypes_Positions_PositionId",
                table: "ShiftTypes",
                column: "PositionId",
                principalTable: "Positions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
