using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Interfaces.Security;

public static class CurrentUserExtensions
{
    public static int RequireEmployeeId(this ICurrentUserService currentUser) =>
        currentUser.EmployeeId
        ?? throw new ForbiddenAccessException("Обліковий запис не пов'язаний із працівником.");
}
