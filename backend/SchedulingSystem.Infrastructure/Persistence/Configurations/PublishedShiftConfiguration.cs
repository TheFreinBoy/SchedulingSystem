using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class PublishedShiftConfiguration : IEntityTypeConfiguration<PublishedShift>
{
    public void Configure(EntityTypeBuilder<PublishedShift> builder)
    {
        builder.ToTable("PublishedShifts", t =>
            t.HasCheckConstraint("ck_published_shifts_time", "start_time <> end_time"));

        // Зміну не можна перезаписати, якщо її тим часом зайняв хтось інший.
        builder.Property(s => s.EmployeeId).IsConcurrencyToken();

        builder.HasIndex(s => new { s.EmployeeId, s.Date })
            .IsUnique()
            .HasFilter("employee_id IS NOT NULL");

        builder.HasIndex(s => new { s.Date, s.ShiftTypeId });

        builder.HasOne(s => s.Employee)
            .WithMany()
            .HasForeignKey(s => s.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.ShiftType)
            .WithMany()
            .HasForeignKey(s => s.ShiftTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
