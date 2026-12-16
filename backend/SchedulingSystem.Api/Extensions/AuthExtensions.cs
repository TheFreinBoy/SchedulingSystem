using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Infrastructure.Security;

namespace SchedulingSystem.Api.Extensions;

public static class AuthPolicies
{
    public const string Admin = "Admin";
}

public static class AuthExtensions
{
    public const string LoginRateLimit = "login";

    public static IServiceCollection AddJwtAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = JwtOptions.Load(configuration);
        services.AddSingleton(jwt);

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = jwt.GetSigningKey(),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = AppClaims.UserId,
                    RoleClaimType = AppClaims.Role,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = EnsureSessionIsValidAsync,
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        await WriteProblemAsync(
                            context.HttpContext,
                            StatusCodes.Status401Unauthorized,
                            "Потрібен вхід",
                            "Увійдіть у систему, щоб продовжити.");
                    },
                    OnForbidden = context => WriteProblemAsync(
                        context.HttpContext,
                        StatusCodes.Status403Forbidden,
                        "Доступ заборонено",
                        context.HttpContext.User.HasClaim(c => c.Type == AppClaims.MustChangePassword)
                            ? "Спершу змініть тимчасовий пароль."
                            : "Ця дія доступна лише адміністратору.")
                };
            });

        // [Authorize] без політики пропускає й тих, хто ще має змінити тимчасовий пароль.
        // Усе інше, зокрема ендпоінти без жодного атрибута, вимагає повноцінного входу.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(RequireFullAccess(new AuthorizationPolicyBuilder()).Build())
            .AddPolicy(AuthPolicies.Admin, policy => RequireFullAccess(policy).RequireRole(UserRoles.Admin));

        return services;
    }

    /// <summary>Обмежує кількість спроб входу з однієї адреси, щоб пароль не можна було підібрати.</summary>
    public static IServiceCollection AddLoginRateLimit(this IServiceCollection services, IConfiguration configuration)
    {
        int attemptsPerMinute = configuration.GetValue("Auth:LoginAttemptsPerMinute", 10);

        return services.AddRateLimiter(options =>
        {
            options.AddPolicy(LoginRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = attemptsPerMinute,
                    Window = TimeSpan.FromMinutes(1)
                }));

            options.OnRejected = async (context, _) => await WriteProblemAsync(
                context.HttpContext,
                StatusCodes.Status429TooManyRequests,
                "Забагато спроб",
                "Забагато спроб входу. Зачекайте хвилину й спробуйте ще раз.");
        });
    }

    private static AuthorizationPolicyBuilder RequireFullAccess(AuthorizationPolicyBuilder policy) =>
        policy
            .RequireAuthenticatedUser()
            .RequireAssertion(context => !context.User.HasClaim(c => c.Type == AppClaims.MustChangePassword));

    // Токен діє кілька годин, тому блокування та зміна пароля перевіряються при кожному запиті.
    private static async Task EnsureSessionIsValidAsync(TokenValidatedContext context)
    {
        var authService = context.HttpContext.RequestServices.GetRequiredService<IAuthService>();

        bool isValid =
            int.TryParse(context.Principal?.FindFirst(AppClaims.UserId)?.Value, CultureInfo.InvariantCulture, out int userId) &&
            int.TryParse(context.Principal.FindFirst(AppClaims.TokenVersion)?.Value, CultureInfo.InvariantCulture, out int version) &&
            await authService.IsSessionValidAsync(userId, version, context.HttpContext.RequestAborted);

        if (!isValid)
            context.Fail("Сеанс більше не дійсний.");
    }

    private static Task WriteProblemAsync(HttpContext context, int status, string title, string detail)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(
            new ProblemDetails { Status = status, Title = title, Detail = detail, Instance = context.Request.Path },
            options: null,
            contentType: "application/problem+json",
            context.RequestAborted);
    }
}
