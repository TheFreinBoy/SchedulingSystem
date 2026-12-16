using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Api.Extensions;
using SchedulingSystem.Application.DTOs.Availabilities;
using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeeAvailabilitiesController(IAvailabilityService availabilityService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EmployeeAvailabilityDto>>> GetAvailabilities(
        [FromQuery] int? employeeId,
        CancellationToken cancellationToken) =>
        Ok(await availabilityService.GetAllAsync(employeeId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<ActionMessageResponse>> CreateAvailability(
        [FromBody] UpsertAvailabilityRequest request,
        CancellationToken cancellationToken) =>
        Ok(await availabilityService.CreateAsync(request, cancellationToken));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ActionMessageResponse>> UpdateAvailability(
        int id,
        [FromBody] UpsertAvailabilityRequest request,
        CancellationToken cancellationToken) =>
        Ok(await availabilityService.UpdateAsync(id, request, cancellationToken));

    [HttpGet("{id:int}/Impact")]
    [Authorize(Policy = AuthPolicies.Admin)]
    public async Task<ActionResult<AbsenceImpactDto>> GetImpact(int id, CancellationToken cancellationToken) =>
        Ok(await availabilityService.GetImpactAsync(id, cancellationToken));

    [HttpPost("{id:int}/Review")]
    [Authorize(Policy = AuthPolicies.Admin)]
    public async Task<ActionResult<ActionMessageResponse>> Review(
        int id,
        [FromBody] ReviewAvailabilityRequest request,
        CancellationToken cancellationToken) =>
        Ok(await availabilityService.ReviewAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ActionMessageResponse>> DeleteAvailability(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await availabilityService.DeleteAsync(id, cancellationToken));
}
