using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Api.Extensions;
using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Api.Controllers;

/// <summary>Вакантні зміни, які працівники беруть самостійно.</summary>
[ApiController]
[Route("api/[controller]")]
public class OpenShiftsController(IOpenShiftService openShiftService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OpenShiftDto>>> GetAvailable(CancellationToken cancellationToken) =>
        Ok(await openShiftService.GetForCurrentEmployeeAsync(cancellationToken));

    [HttpPost("Take")]
    public async Task<ActionResult<ActionMessageResponse>> Take(
        [FromBody] ShiftSlot slot,
        CancellationToken cancellationToken) =>
        Ok(await openShiftService.TakeAsync(slot, cancellationToken));

    [HttpDelete("Requests/{id:int}")]
    public async Task<ActionResult<ActionMessageResponse>> CancelRequest(int id, CancellationToken cancellationToken) =>
        Ok(await openShiftService.CancelRequestAsync(id, cancellationToken));

    [HttpGet("Requests")]
    [Authorize(Policy = AuthPolicies.Admin)]
    public async Task<ActionResult<IReadOnlyList<OpenShiftRequestDto>>> GetRequests(CancellationToken cancellationToken) =>
        Ok(await openShiftService.GetPendingRequestsAsync(cancellationToken));

    [HttpPost("Requests/{id:int}/Review")]
    [Authorize(Policy = AuthPolicies.Admin)]
    public async Task<ActionResult<ActionMessageResponse>> Review(
        int id,
        [FromBody] ReviewOpenShiftRequest request,
        CancellationToken cancellationToken) =>
        Ok(await openShiftService.ReviewAsync(id, request, cancellationToken));
}
