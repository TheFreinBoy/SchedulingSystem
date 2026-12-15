using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace SchedulingSystem.Infrastructure.Persistence;

/// <summary>Переводить назви таблиць, колонок, ключів та індексів у snake_case, прийнятий у PostgreSQL.</summary>
internal static partial class SnakeCaseNamingExtensions
{
    public static void UseSnakeCaseNames(this ModelBuilder modelBuilder)
    {
        var entities = modelBuilder.Model.GetEntityTypes().ToList();

        // Спершу таблиці й колонки: типові назви ключів та індексів будуються на їх основі.
        foreach (var entity in entities)
        {
            entity.SetTableName(ToSnakeCase(entity.GetTableName()!));

            foreach (var property in entity.GetProperties())
                property.SetColumnName(ToSnakeCase(property.Name));
        }

        foreach (var entity in entities)
        {
            foreach (var key in entity.GetKeys())
                key.SetName(key.GetDefaultName()!.ToLowerInvariant());

            foreach (var foreignKey in entity.GetForeignKeys())
                foreignKey.SetConstraintName(foreignKey.GetDefaultName()!.ToLowerInvariant());

            foreach (var index in entity.GetIndexes())
                index.SetDatabaseName(index.GetDefaultDatabaseName()!.ToLowerInvariant());
        }
    }

    private static string ToSnakeCase(string name) =>
        WordBoundary().Replace(name, "$1_$2").ToLowerInvariant();

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex WordBoundary();
}
