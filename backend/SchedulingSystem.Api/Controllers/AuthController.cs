using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SchedulingSystem.Api.Extensions;
using SchedulingSystem.Application.DTOs.Auth;
using SchedulingSystem.Application.Interfaces.Services;

namespace SchedulingSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("Login")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthExtensions.LoginRateLimit)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken) =>
        Ok(await authService.LoginAsync(request, cancellationToken));

    [HttpGet("Me")]
    [Authorize]
    public async Task<ActionResult<UserProfileDto>> GetProfile(CancellationToken cancellationToken) =>
        Ok(await authService.GetProfileAsync(cancellationToken));

    [HttpPost("ChangePassword")]
    [Authorize]
    public async Task<ActionResult<AuthResponse>> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken) =>
        Ok(await authService.ChangePasswordAsync(request, cancellationToken));
}
