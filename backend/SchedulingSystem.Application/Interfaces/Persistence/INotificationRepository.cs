using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Persistence;

public interface INotificationRepository
{
    Task<IReadOnlyList<Notification>> GetLatestAsync(int userId, int count, CancellationToken cancellationToken = default);
    Task<int> CountUnreadAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>Виконується одразу, без виклику <see cref="IUnitOfWork"/>.</summary>
    Task MarkReadAsync(int userId, int upToId, CancellationToken cancellationToken = default);

    void AddRange(IEnumerable<Notification> notifications);
}
