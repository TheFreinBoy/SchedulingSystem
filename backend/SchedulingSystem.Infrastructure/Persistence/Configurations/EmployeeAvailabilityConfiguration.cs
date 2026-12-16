using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class EmployeeAvailabilityConfiguration : IEntityTypeConfiguration<EmployeeAvailability>
{
    public void Configure(EntityTypeBuilder<EmployeeAvailability> builder)
    {
        // Перетин періодів одного працівника забороняє EXCLUDE-обмеження
        // ex_employee_availabilities_no_overlap (SQL у міграції).
        // Відхилені запити воно не враховує.
        builder.ToTable("EmployeeAvailabilities", t =>
        {
            t.HasCheckConstraint("ck_employee_availabilities_dates", "end_date >= start_date");
            t.HasCheckConstraint(
                "ck_employee_availabilities_status",
                $"status IN ('{RequestStatuses.Pending}', '{RequestStatuses.Approved}', '{RequestStatuses.Rejected}')");
        });

        // Працівник і адміністратор можуть одночасно змінювати один запит: друга зміна отримає конфлікт.
        builder.Property(a => a.UpdatedAt).IsConcurrencyToken();

        builder.Property(a => a.Comment).HasMaxLength(FieldLengths.AbsenceComment);
        builder.Property(a => a.ReviewComment).HasMaxLength(FieldLengths.AbsenceComment);
        builder.Property(a => a.Status).HasMaxLength(FieldLengths.RequestStatus);

        builder.HasIndex(a => new { a.EmployeeId, a.StartDate, a.EndDate });

        builder.HasOne(a => a.Employee)
            .WithMany(e => e.Availabilities)
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.AbsenceType)
            .WithMany(t => t.Availabilities)
            .HasForeignKey(a => a.AbsenceTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
