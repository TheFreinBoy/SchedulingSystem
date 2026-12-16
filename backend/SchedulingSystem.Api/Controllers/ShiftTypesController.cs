using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Api.Extensions;
using SchedulingSystem.Application.DTOs.ShiftTypes;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AuthPolicies.Admin)]
public class ShiftTypesController(IShiftTypeService shiftTypeService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ShiftTypeDto>>> GetShiftTypes(CancellationToken cancellationToken) =>
        Ok(await shiftTypeService.GetAllAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<ShiftTypeDto>> CreateShiftType(
        [FromBody] UpsertShiftTypeRequest request,
        CancellationToken cancellationToken)
    {
        var created = await shiftTypeService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetShiftTypes), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ShiftTypeDto>> UpdateShiftType(
        int id,
        [FromBody] UpsertShiftTypeRequest request,
        CancellationToken cancellationToken) =>
        Ok(await shiftTypeService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteShiftType(int id, CancellationToken cancellationToken)
    {
        await shiftTypeService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
