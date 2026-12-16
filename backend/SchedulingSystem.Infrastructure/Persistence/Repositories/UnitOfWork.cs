using Microsoft.EntityFrameworkCore;
using Npgsql;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Infrastructure.Persistence.Repositories;

public class UnitOfWork(ApplicationDbContext context) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Цей запис щойно змінив або видалив інший користувач. Оновіть сторінку.");
        }
        catch (Exception ex) when (ToDomainException(FindPostgresException(ex)) is { } domainException)
        {
            throw domainException;
        }
    }

    // Сервіси перевіряють ці правила заздалегідь. Сюди потрапляють лише одночасні запити,
    // які встигли пройти перевірку, тож користувач має побачити конфлікт, а не помилку 500.
    private static DomainException? ToDomainException(PostgresException? exception) =>
        exception?.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation =>
                new ConflictException("Такий запис уже існує. Оновіть сторінку та спробуйте ще раз."),
            PostgresErrorCodes.ExclusionViolation =>
                new ConflictException("Період перетинається з уже наявним записом відсутності."),
            PostgresErrorCodes.ForeignKeyViolation =>
                new ConflictException("Операцію неможливо виконати: запис пов'язаний з іншими даними."),
            // Одночасні вставки, які перевіряє EXCLUDE, можуть заблокувати одна одну: PostgreSQL скасовує зайві.
            PostgresErrorCodes.DeadlockDetected =>
                new ConflictException("Ці дані щойно змінював інший запит. Оновіть сторінку та спробуйте ще раз."),
            _ => null
        };

    // Тимчасові збої (зокрема взаємне блокування) EF Core загортає ще в один виняток, тому потрібен увесь ланцюжок.
    private static PostgresException? FindPostgresException(Exception? exception)
    {
        while (exception is not null and not PostgresException)
            exception = exception.InnerException;

        return exception as PostgresException;
    }
}
