using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Interfaces.Security;

public interface IJwtTokenGenerator
{
    AccessToken Generate(User user);
}

public record AccessToken(string Value, DateTime ExpiresAt);
