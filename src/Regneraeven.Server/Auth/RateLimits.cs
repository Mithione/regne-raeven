using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Regneraeven.Server.Auth;

/// <summary>Limits how often one IP address may try to log in, create families and join families.</summary>
public static class RateLimits
{
    public const string Login = "login";

    public static IServiceCollection AddLoginRateLimit(this IServiceCollection services, IConfiguration config)
    {
        var perWindow = config.GetValue("RateLimit:LoginAttempts", 20);
        var window = TimeSpan.FromMinutes(config.GetValue("RateLimit:WindowMinutes", 5));
        return services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                await context.HttpContext.Response.WriteAsync("For mange forsøg på kort tid. Vent et par minutter, og prøv igen.", token);
            };
            // Container Apps puts the caller's address in X-Forwarded-For; UseForwardedHeaders turns it into RemoteIpAddress.
            o.AddPolicy(Login, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "ukendt",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = perWindow, Window = window, QueueLimit = 0 }));
        });
    }
}
