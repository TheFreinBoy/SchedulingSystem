using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class ShiftStaffingNormConfiguration : IEntityTypeConfiguration<ShiftStaffingNorm>
{
    public void Configure(EntityTypeBuilder<ShiftStaffingNorm> builder)
    {
        // Нумерація днів збігається з extract(dow) у PostgreSQL: 0 = неділя, 6 = субота.
        builder.ToTable("ShiftStaffingNorms", t =>
        {
            t.HasCheckConstraint("ck_shift_staffing_norms_day_of_week", "day_of_week BETWEEN 0 AND 6");
            t.HasCheckConstraint("ck_shift_staffing_norms_count", "required_staff_count >= 0");
        });

        builder.HasKey(n => new { n.ShiftTypeId, n.DayOfWeek });

        builder.Property(n => n.DayOfWeek).HasConversion<short>();

        builder.HasOne<ShiftType>()
            .WithMany(st => st.StaffingNorms)
            .HasForeignKey(n => n.ShiftTypeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
