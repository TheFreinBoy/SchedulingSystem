using Microsoft.EntityFrameworkCore;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Repositories;

public class NotificationRepository(ApplicationDbContext context) : INotificationRepository
{
    public async Task<IReadOnlyList<Notification>> GetLatestAsync(
        int userId,
        int count,
        CancellationToken cancellationToken = default) =>
        await context.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.Id)
            .Take(count)
            .ToListAsync(cancellationToken);

    public Task<int> CountUnreadAsync(int userId, CancellationToken cancellationToken = default) =>
        context.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);

    public Task MarkReadAsync(int userId, int upToId, CancellationToken cancellationToken = default) =>
        context.Notifications
            .Where(n => n.UserId == userId && n.Id <= upToId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), cancellationToken);

    public void AddRange(IEnumerable<Notification> notifications) => context.Notifications.AddRange(notifications);
}
