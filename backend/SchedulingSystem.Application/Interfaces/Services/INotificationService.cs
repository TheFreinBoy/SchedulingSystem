using SchedulingSystem.Application.DTOs.Notifications;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface INotificationService
{
    Task<NotificationFeedDto> GetOwnAsync(CancellationToken cancellationToken = default);
    Task MarkOwnReadAsync(int upToId, CancellationToken cancellationToken = default);

    // Методи нижче лише додають сповіщення: вони зберігаються однією транзакцією з дією, про яку повідомляють.

    Task NotifyAdminsAsync(string type, string message, CancellationToken cancellationToken = default);

    /// <summary>Працівники без облікового запису або із закритим доступом пропускаються.</summary>
    Task NotifyEmployeesAsync(
        string type,
        IReadOnlyDictionary<int, string> messagesByEmployeeId,
        CancellationToken cancellationToken = default);
}
