using SchedulingSystem.Application.DTOs.Notifications;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Security;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Services;

public class NotificationService(
    INotificationRepository notificationRepository,
    IUserRepository userRepository,
    ICurrentUserService currentUser) : INotificationService
{
    private const int FeedSize = 30;

    public async Task<NotificationFeedDto> GetOwnAsync(CancellationToken cancellationToken = default)
    {
        var items = await notificationRepository.GetLatestAsync(currentUser.UserId, FeedSize, cancellationToken);
        int unreadCount = await notificationRepository.CountUnreadAsync(currentUser.UserId, cancellationToken);

        return new NotificationFeedDto(
            unreadCount,
            items.Select(n => new NotificationDto(n.Id, n.Type, n.Message, n.IsRead, n.CreatedAt)).ToList());
    }

    public Task MarkOwnReadAsync(int upToId, CancellationToken cancellationToken = default) =>
        notificationRepository.MarkReadAsync(currentUser.UserId, upToId, cancellationToken);

    public async Task NotifyAdminsAsync(string type, string message, CancellationToken cancellationToken = default)
    {
        var adminIds = await userRepository.GetActiveAdminIdsAsync(cancellationToken);
        notificationRepository.AddRange(adminIds.Select(id => Create(id, type, message)));
    }

    public async Task NotifyEmployeesAsync(
        string type,
        IReadOnlyDictionary<int, string> messagesByEmployeeId,
        CancellationToken cancellationToken = default)
    {
        if (messagesByEmployeeId.Count == 0)
            return;

        var userIds = await userRepository.GetActiveIdsByEmployeeAsync(
            messagesByEmployeeId.Keys.ToList(),
            cancellationToken);

        notificationRepository.AddRange(userIds.Select(u => Create(u.Value, type, messagesByEmployeeId[u.Key])));
    }

    private static Notification Create(int userId, string type, string message) =>
        new() { UserId = userId, Type = type, Message = message };
}
