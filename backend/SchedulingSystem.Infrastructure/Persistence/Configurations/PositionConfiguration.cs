using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class PositionConfiguration : IEntityTypeConfiguration<Position>
{
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.ToTable("Positions", t =>
            t.HasCheckConstraint("ck_positions_name", "btrim(name) <> ''"));

        // Унікальність назви без урахування регістру забезпечує індекс ux_positions_name_lower,
        // створений у міграції через SQL: EF Core не підтримує індекси за виразом.
        builder.Property(p => p.Name).HasMaxLength(FieldLengths.PositionName).UseCollation(Collations.Ukrainian);
    }
}
