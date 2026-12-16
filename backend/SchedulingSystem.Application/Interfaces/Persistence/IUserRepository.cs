using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

/// <summary>Облікові записи завантажуються разом із працівником і його посадою.</summary>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByEmployeeIdAsync(int employeeId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> AnyAdminAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<int>> GetActiveAdminIdsAsync(CancellationToken cancellationToken = default);

    /// <summary>Активні облікові записи працівників: ідентифікатор працівника → ідентифікатор користувача.</summary>
    Task<IReadOnlyDictionary<int, int>> GetActiveIdsByEmployeeAsync(
        IReadOnlyCollection<int> employeeIds,
        CancellationToken cancellationToken = default);

    void Add(User user);
    void Remove(User user);
}
