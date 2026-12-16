using Microsoft.EntityFrameworkCore;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Repositories;

public class UserRepository(ApplicationDbContext context) : IUserRepository
{
    private IQueryable<User> UsersWithEmployee =>
        context.Users.Include(u => u.Employee).ThenInclude(e => e!.Position);

    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        UsersWithEmployee.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.ToLower();
        return UsersWithEmployee.FirstOrDefaultAsync(u => u.Email.ToLower() == normalized, cancellationToken);
    }

    public Task<User?> GetByEmployeeIdAsync(int employeeId, CancellationToken cancellationToken = default) =>
        UsersWithEmployee.FirstOrDefaultAsync(u => u.EmployeeId == employeeId, cancellationToken);

    public Task<bool> ExistsByEmailAsync(
        string email,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.ToLower();
        return context.Users.AnyAsync(
            u => (!excludeId.HasValue || u.Id != excludeId.Value) && u.Email.ToLower() == normalized,
            cancellationToken);
    }

    public Task<bool> AnyAdminAsync(CancellationToken cancellationToken = default) =>
        context.Users.AnyAsync(u => u.Role == UserRoles.Admin, cancellationToken);

    public async Task<IReadOnlyList<int>> GetActiveAdminIdsAsync(CancellationToken cancellationToken = default) =>
        await context.Users
            .Where(u => u.Role == UserRoles.Admin && u.IsActive)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> GetActiveIdsByEmployeeAsync(
        IReadOnlyCollection<int> employeeIds,
        CancellationToken cancellationToken = default) =>
        await context.Users
            .Where(u => u.IsActive && u.EmployeeId != null && employeeIds.Contains(u.EmployeeId.Value))
            .ToDictionaryAsync(u => u.EmployeeId!.Value, u => u.Id, cancellationToken);

    public void Add(User user) => context.Users.Add(user);

    public void Remove(User user) => context.Users.Remove(user);
}
