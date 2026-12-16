using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Api.Extensions;
using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Api.Controllers;

/// <summary>Опублікований графік: його бачать усі працівники.</summary>
[ApiController]
[Route("api/[controller]")]
public class PublishedScheduleController(ISchedulePublicationService publicationService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PublishedShiftDto>>> GetPublished(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] int? positionId,
        CancellationToken cancellationToken) =>
        Ok(await publicationService.GetPublishedAsync(startDate, endDate, positionId, cancellationToken));

    [HttpGet("Status")]
    [Authorize(Policy = AuthPolicies.Admin)]
    public async Task<ActionResult<PublicationStatusDto>> GetStatus(
        [FromQuery] int? positionId,
        CancellationToken cancellationToken) =>
        Ok(await publicationService.GetStatusAsync(positionId, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AuthPolicies.Admin)]
    public async Task<ActionResult<ActionMessageResponse>> Publish(
        [FromBody] PublishScheduleRequest request,
        CancellationToken cancellationToken) =>
        Ok(await publicationService.PublishAsync(request, cancellationToken));
}
