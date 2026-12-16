using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class OpenShiftRequestConfiguration : IEntityTypeConfiguration<OpenShiftRequest>
{
    public void Configure(EntityTypeBuilder<OpenShiftRequest> builder)
    {
        builder.ToTable("OpenShiftRequests", t =>
        {
            t.HasCheckConstraint("ck_open_shift_requests_time", "start_time <> end_time");
            t.HasCheckConstraint(
                "ck_open_shift_requests_status",
                $"status IN ('{RequestStatuses.Pending}', '{RequestStatuses.Approved}', '{RequestStatuses.Rejected}')");
        });

        builder.Property(r => r.Status).HasMaxLength(FieldLengths.RequestStatus);
        builder.Property(r => r.ReviewComment).HasMaxLength(FieldLengths.AbsenceComment);

        // Працівник може відкликати запит саме тоді, коли адміністратор його схвалює.
        builder.Property(r => r.UpdatedAt).IsConcurrencyToken();

        builder.HasIndex(r => new { r.EmployeeId, r.Date, r.ShiftTypeId, r.StartTime, r.EndTime })
            .HasDatabaseName("ux_open_shift_requests_pending")
            .IsUnique()
            .HasFilter($"status = '{RequestStatuses.Pending}'");

        builder.HasIndex(r => new { r.Date, r.ShiftTypeId });

        builder.HasOne(r => r.Employee)
            .WithMany()
            .HasForeignKey(r => r.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.ShiftType)
            .WithMany()
            .HasForeignKey(r => r.ShiftTypeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
