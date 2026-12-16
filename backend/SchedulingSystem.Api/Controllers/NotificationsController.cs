using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Application.DTOs.Notifications;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Api.Controllers;

/// <summary>Сповіщення поточного користувача.</summary>
[ApiController]
[Route("api/[controller]")]
public class NotificationsController(INotificationService notificationService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<NotificationFeedDto>> GetOwn(CancellationToken cancellationToken) =>
        Ok(await notificationService.GetOwnAsync(cancellationToken));

    [HttpPost("Read")]
    public async Task<IActionResult> MarkRead(
        [FromBody] MarkNotificationsReadRequest request,
        CancellationToken cancellationToken)
    {
        await notificationService.MarkOwnReadAsync(request.UpToId, cancellationToken);
        return NoContent();
    }
}
