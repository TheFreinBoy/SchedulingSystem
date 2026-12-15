using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class ShiftTypeConfiguration : IEntityTypeConfiguration<ShiftType>
{
    public void Configure(EntityTypeBuilder<ShiftType> builder)
    {
        builder.ToTable("ShiftTypes", t =>
        {
            t.HasCheckConstraint("ck_shift_types_name", "btrim(name) <> ''");
            t.HasCheckConstraint("ck_shift_types_short_code", "btrim(short_code) <> ''");
            t.HasCheckConstraint("ck_shift_types_time", "start_time <> end_time");
            t.HasCheckConstraint("ck_shift_types_required_staff_count", "required_staff_count > 0");
        });

        builder.Property(st => st.Name).HasMaxLength(FieldLengths.ShiftTypeName).UseCollation(Collations.Ukrainian);
        builder.Property(st => st.ShortCode).HasMaxLength(FieldLengths.ShiftTypeShortCode);

        builder.HasIndex(st => new { st.PositionId, st.ShortCode })
            .IsUnique();

        builder.HasOne(st => st.Position)
            .WithMany(p => p.ShiftTypes)
            .HasForeignKey(st => st.PositionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
