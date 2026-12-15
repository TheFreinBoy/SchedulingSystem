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
        catch (DbUpdateException ex) when (ToDomainException(ex.InnerException) is { } domainException)
        {
            throw domainException;
        }
    }

    // Сервіси перевіряють ці правила заздалегідь. Сюди потрапляють лише одночасні запити,
    // які встигли пройти перевірку, тож користувач має побачити конфлікт, а не помилку 500.
    private static DomainException? ToDomainException(Exception? exception) =>
        (exception as PostgresException)?.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation =>
                new ConflictException("Такий запис уже існує. Оновіть сторінку та спробуйте ще раз."),
            PostgresErrorCodes.ExclusionViolation =>
                new ConflictException("Період перетинається з уже наявним записом відсутності."),
            PostgresErrorCodes.ForeignKeyViolation =>
                new ConflictException("Операцію неможливо виконати: запис пов'язаний з іншими даними."),
            _ => null
        };
}
