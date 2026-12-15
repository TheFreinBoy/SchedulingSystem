using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees", t =>
        {
            t.HasCheckConstraint("ck_employees_names", "btrim(first_name) <> '' AND btrim(last_name) <> ''");
            t.HasCheckConstraint("ck_employees_email", "position('@' in email) > 1");
            t.HasCheckConstraint("ck_employees_max_hours_per_week", "max_hours_per_week BETWEEN 1 AND 168");
            t.HasCheckConstraint("ck_employees_pattern", "work_days_pattern > 0 AND off_days_pattern > 0");
        });

        builder.Property(e => e.FirstName).HasMaxLength(FieldLengths.PersonName).UseCollation(Collations.Ukrainian);
        builder.Property(e => e.LastName).HasMaxLength(FieldLengths.PersonName).UseCollation(Collations.Ukrainian);
        builder.Property(e => e.MiddleName).HasMaxLength(FieldLengths.PersonName).UseCollation(Collations.Ukrainian);

        // Унікальність без урахування регістру: індекс ux_employees_email_lower (SQL у міграції).
        builder.Property(e => e.Email).HasMaxLength(FieldLengths.Email);

        builder.HasOne(e => e.Position)
            .WithMany(p => p.Employees)
            .HasForeignKey(e => e.PositionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
