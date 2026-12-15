using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Application.DTOs.Availabilities;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AbsenceTypesController(IAvailabilityService availabilityService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AbsenceTypeDto>>> GetAbsenceTypes(
        CancellationToken cancellationToken) =>
        Ok(await availabilityService.GetAbsenceTypesAsync(cancellationToken));
}
