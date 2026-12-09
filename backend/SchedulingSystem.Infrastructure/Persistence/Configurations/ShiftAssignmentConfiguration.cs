using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class ShiftAssignmentConfiguration : IEntityTypeConfiguration<ShiftAssignment>
{
    public void Configure(EntityTypeBuilder<ShiftAssignment> builder)
    {
        builder.ToTable("ShiftAssignments");

        builder.HasIndex(sa => new { sa.EmployeeId, sa.Date })
            .IsUnique()
            .HasFilter("\"EmployeeId\" IS NOT NULL");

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
