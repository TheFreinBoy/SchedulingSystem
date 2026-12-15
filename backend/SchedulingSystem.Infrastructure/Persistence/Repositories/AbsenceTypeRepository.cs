using Microsoft.EntityFrameworkCore;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Repositories;

public class AbsenceTypeRepository(ApplicationDbContext context) : IAbsenceTypeRepository
{
    public async Task<IReadOnlyList<AbsenceType>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await context.AbsenceTypes
            .AsNoTracking()
            .OrderBy(t => t.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default) =>
        context.AbsenceTypes.AnyAsync(t => t.Id == id, cancellationToken);
}
