namespace SchedulingSystem.Application.DTOs.Notifications;

public record NotificationDto(int Id, string Type, string Message, bool IsRead, DateTime CreatedAt);

/// <summary>Останні сповіщення та загальна кількість непрочитаних.</summary>
public record NotificationFeedDto(int UnreadCount, IReadOnlyList<NotificationDto> Items);

/// <summary>
/// Прочитаними стають сповіщення до вказаного включно: те, що надійшло вже після відкриття списку,
/// користувач ще не бачив.
/// </summary>
public record MarkNotificationsReadRequest(int UpToId);
