using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class ShiftStaffingExceptionConfiguration : IEntityTypeConfiguration<ShiftStaffingException>
{
    public void Configure(EntityTypeBuilder<ShiftStaffingException> builder)
    {
        builder.ToTable("ShiftStaffingExceptions", t =>
            t.HasCheckConstraint("ck_shift_staffing_exceptions_count", "required_staff_count >= 0"));

        builder.HasKey(e => new { e.ShiftTypeId, e.Date });

        builder.Property(e => e.Comment).HasMaxLength(FieldLengths.StaffingExceptionComment);

        builder.HasOne<ShiftType>()
            .WithMany(st => st.StaffingExceptions)
            .HasForeignKey(e => e.ShiftTypeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
