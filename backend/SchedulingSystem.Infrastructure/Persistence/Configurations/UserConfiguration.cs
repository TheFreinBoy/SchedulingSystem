using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", t =>
        {
            t.HasCheckConstraint("ck_users_email", "position('@' in email) > 1");
            t.HasCheckConstraint("ck_users_password_hash", "password_hash <> ''");
            t.HasCheckConstraint("ck_users_role", $"role IN ('{UserRoles.Admin}', '{UserRoles.Employee}')");
            t.HasCheckConstraint(
                "ck_users_employee_link",
                $"role <> '{UserRoles.Employee}' OR employee_id IS NOT NULL");
        });

        // Унікальність без урахування регістру: індекс ux_users_email_lower (SQL у міграції).
        builder.Property(u => u.Email).HasMaxLength(FieldLengths.Email);
        builder.Property(u => u.PasswordHash).HasMaxLength(FieldLengths.PasswordHash);
        builder.Property(u => u.Role).HasMaxLength(FieldLengths.Role);

        builder.HasOne(u => u.Employee)
            .WithOne(e => e.User)
            .HasForeignKey<User>(u => u.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
