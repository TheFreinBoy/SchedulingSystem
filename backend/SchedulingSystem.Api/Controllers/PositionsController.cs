using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Positions;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PositionsController(IPositionService positionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PositionDto>>> GetPositions(CancellationToken cancellationToken) =>
        Ok(await positionService.GetAllAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<PositionDto>> CreatePosition(
        [FromBody] UpsertPositionRequest request,
        CancellationToken cancellationToken)
    {
        var created = await positionService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetPositions), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PositionDto>> UpdatePosition(
        int id,
        [FromBody] UpsertPositionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await positionService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ActionMessageResponse>> DeletePosition(
        int id,
        CancellationToken cancellationToken) =>
        Ok(await positionService.DeleteAsync(id, cancellationToken));
}
