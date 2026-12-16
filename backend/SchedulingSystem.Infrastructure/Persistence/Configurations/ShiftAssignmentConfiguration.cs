using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class ShiftAssignmentConfiguration : IEntityTypeConfiguration<ShiftAssignment>
{
    public void Configure(EntityTypeBuilder<ShiftAssignment> builder)
    {
        builder.ToTable("ShiftAssignments", t =>
        {
            t.HasCheckConstraint("ck_shift_assignments_time", "start_time <> end_time");
            t.HasCheckConstraint(
                "ck_shift_assignments_status",
                $"status IN ('{ShiftAssignmentStatuses.Unassigned}', '{ShiftAssignmentStatuses.Generated}', '{ShiftAssignmentStatuses.Manual}')");
            t.HasCheckConstraint(
                "ck_shift_assignments_status_employee",
                $"(status = '{ShiftAssignmentStatuses.Unassigned}') = (employee_id IS NULL)");
        });

        builder.Property(sa => sa.Status).HasMaxLength(FieldLengths.AssignmentStatus);

        // Зміну не можна перезаписати, якщо її тим часом зайняв хтось інший.
        builder.Property(sa => sa.EmployeeId).IsConcurrencyToken();

        builder.HasIndex(sa => new { sa.EmployeeId, sa.Date })
            .IsUnique()
            .HasFilter("employee_id IS NOT NULL");

        builder.HasIndex(sa => new { sa.Date, sa.ShiftTypeId });

        builder.HasOne(sa => sa.Employee)
            .WithMany(e => e.ShiftAssignments)
            .HasForeignKey(sa => sa.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sa => sa.ShiftType)
            .WithMany(st => st.ShiftAssignments)
            .HasForeignKey(sa => sa.ShiftTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
