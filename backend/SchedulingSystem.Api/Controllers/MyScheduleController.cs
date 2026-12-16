using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Api.Controllers;

/// <summary>Особистий графік поточного працівника.</summary>
[ApiController]
[Route("api/[controller]")]
public class MyScheduleController(IMyScheduleService myScheduleService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<MyScheduleDto>> GetOwn(CancellationToken cancellationToken) =>
        Ok(await myScheduleService.GetOwnAsync(cancellationToken));
}
