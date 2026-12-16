using System.Globalization;
using Microsoft.AspNetCore.Http;
using SchedulingSystem.Application.Interfaces.Security;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Infrastructure.Security;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public int UserId =>
        ReadInt(AppClaims.UserId) ?? throw new AuthenticationFailedException("Увійдіть у систему ще раз.");

    public int? EmployeeId => ReadInt(AppClaims.EmployeeId);

    public bool IsAdmin => httpContextAccessor.HttpContext?.User.IsInRole(UserRoles.Admin) ?? false;

    private int? ReadInt(string claimType) =>
        int.TryParse(
            httpContextAccessor.HttpContext?.User.FindFirst(claimType)?.Value,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out int value)
            ? value
            : null;
}
