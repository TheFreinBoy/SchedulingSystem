using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Configurations;

public class AbsenceTypeConfiguration : IEntityTypeConfiguration<AbsenceType>
{
    public void Configure(EntityTypeBuilder<AbsenceType> builder)
    {
        // Початкові значення довідника та індекс ux_absence_types_name_lower додає міграція.
        builder.ToTable("AbsenceTypes", t =>
            t.HasCheckConstraint("ck_absence_types_name", "btrim(name) <> ''"));

        builder.Property(t => t.Name).HasMaxLength(FieldLengths.AbsenceTypeName).UseCollation(Collations.Ukrainian);
    }
}
