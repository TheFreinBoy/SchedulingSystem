using System.Globalization;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SchedulingSystem.Application.Interfaces.Security;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Security;

public class JwtTokenGenerator(JwtOptions options) : IJwtTokenGenerator
{
    public AccessToken Generate(User user)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(options.ExpirationMinutes);

        var claims = new Dictionary<string, object>
        {
            [AppClaims.UserId] = user.Id.ToString(CultureInfo.InvariantCulture),
            [AppClaims.Role] = user.Role,
            [AppClaims.TokenVersion] = user.TokenVersion
        };

        if (user.EmployeeId.HasValue)
            claims[AppClaims.EmployeeId] = user.EmployeeId.Value;

        if (user.MustChangePassword)
            claims[AppClaims.MustChangePassword] = true;

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            Claims = claims,
            SigningCredentials = new SigningCredentials(options.GetSigningKey(), SecurityAlgorithms.HmacSha256)
        });

        return new AccessToken(token, expiresAt);
    }
}
