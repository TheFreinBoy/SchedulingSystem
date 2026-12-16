using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Api.Extensions;
using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AuthPolicies.Admin)]
public class ShiftAssignmentsController(IScheduleService scheduleService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ShiftAssignmentDto>>> GetSchedule(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] int? positionId,
        CancellationToken cancellationToken) =>
        Ok(await scheduleService.GetScheduleAsync(startDate, endDate, positionId, cancellationToken));

    [HttpGet("Validate")]
    public async Task<ActionResult<ScheduleAuditReportDto>> ValidateSchedule(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate,
        [FromQuery] int? positionId,
        CancellationToken cancellationToken) =>
        Ok(await scheduleService.ValidateScheduleAsync(startDate, endDate, positionId, cancellationToken));

    [HttpPost("Assign")]
    public async Task<ActionResult<ActionMessageResponse>> AssignShift(
        [FromBody] UpsertShiftAssignmentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await scheduleService.AssignShiftAsync(request, cancellationToken));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ActionMessageResponse>> UpdateAssignment(
        int id,
        [FromBody] UpsertShiftAssignmentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await scheduleService.UpdateAssignmentAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAssignment(int id, CancellationToken cancellationToken)
    {
        await scheduleService.DeleteAssignmentAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("Range")]
    public async Task<ActionResult<ActionMessageResponse>> DeleteShiftsInRange(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate,
        [FromQuery] int? positionId,
        [FromQuery] bool includeManual = false,
        CancellationToken cancellationToken = default) =>
        Ok(await scheduleService.DeleteRangeAsync(startDate, endDate, positionId, includeManual, cancellationToken));

    [HttpPost("Generate")]
    public async Task<ActionResult<ActionMessageResponse>> GenerateSchedule(
        [FromBody] GenerateScheduleRequest request,
        CancellationToken cancellationToken) =>
        Ok(await scheduleService.GenerateScheduleAsync(request, cancellationToken));
}
