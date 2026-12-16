using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchedulingSystem.Api.Extensions;
using SchedulingSystem.Application.DTOs.Auth;
using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Employees;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AuthPolicies.Admin)]
public class EmployeesController(
    IEmployeeService employeeService,
    IAccountService accountService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetEmployees(CancellationToken cancellationToken) =>
        Ok(await employeeService.GetAllAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> CreateEmployee(
        [FromBody] CreateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        var created = await employeeService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetEmployees), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EmployeeDto>> UpdateEmployee(
        int id,
        [FromBody] UpdateEmployeeRequest request,
        CancellationToken cancellationToken) =>
        Ok(await employeeService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteEmployee(int id, CancellationToken cancellationToken)
    {
        var archiveResult = await employeeService.DeleteOrArchiveAsync(id, cancellationToken);
        return archiveResult is not null ? Ok(archiveResult) : NoContent();
    }

    /// <summary>Надає доступ або скидає пароль. Тимчасовий пароль повертається лише тут.</summary>
    [HttpPost("{id:int}/Account")]
    public async Task<ActionResult<AccountCredentialsDto>> GrantAccess(int id, CancellationToken cancellationToken) =>
        Ok(await accountService.GrantAccessAsync(id, cancellationToken));

    [HttpDelete("{id:int}/Account")]
    public async Task<ActionResult<ActionMessageResponse>> RevokeAccess(int id, CancellationToken cancellationToken) =>
        Ok(await accountService.RevokeAccessAsync(id, cancellationToken));
}
