using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class ShiftTypeConfiguration : IEntityTypeConfiguration<ShiftType>
{
    public void Configure(EntityTypeBuilder<ShiftType> builder)
    {
        builder.ToTable("ShiftTypes");

        builder.HasOne(st => st.Position)
            .WithMany(p => p.ShiftTypes)
            .HasForeignKey(st => st.PositionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
