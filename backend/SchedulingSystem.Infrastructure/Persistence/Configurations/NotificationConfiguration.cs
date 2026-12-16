using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications", t => t.HasCheckConstraint(
            "ck_notifications_type",
            $"type IN ('{NotificationTypes.SchedulePublished}', '{NotificationTypes.AbsenceRequest}', '{NotificationTypes.AbsenceDecision}')"));

        builder.Property(n => n.Type).HasMaxLength(FieldLengths.NotificationType);
        builder.Property(n => n.Message).HasMaxLength(FieldLengths.NotificationMessage);
        builder.Property(n => n.CreatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(n => new { n.UserId, n.Id });

        builder.HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
