using System;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using RiftArena.Models;

namespace RiftArena.Helpers;

/// <summary>
/// Request rate limits. Every API request counts towards a per-IP budget; login, register, upload and
/// the endpoints that call Riot have tighter ones of their own, named by the constants below and
/// applied with [EnableRateLimiting]. A request over a limit gets 429 with { "message" } and Retry-After.
/// </summary>
/// <remarks>
/// Limits are kept in memory, per server instance. Behind a reverse proxy every client shares the
/// proxy's IP, so configure forwarded headers (UseForwardedHeaders) before relying on the per-IP ones.
/// </remarks>
public static class RateLimits
{
    /// <summary>Password guesses: 10 a minute per IP.</summary>
    public const string Login = "login";

    /// <summary>New accounts: 5 an hour per IP.</summary>
    public const string Register = "register";

    /// <summary>Image uploads (up to 5 MB each): 20 an hour per user.</summary>
    public const string Upload = "upload";

    /// <summary>Calls that reach Riot's API, whose rate limit all users share: 10 a minute per user.</summary>
    public const string Riot = "riot";

    public static IServiceCollection AddAppRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                Window("ip:" + ClientIp(ctx), 300, TimeSpan.FromMinutes(1)));

            options.AddPolicy(Login, ctx => Window(ClientIp(ctx), 10, TimeSpan.FromMinutes(1)));
            options.AddPolicy(Register, ctx => Window(ClientIp(ctx), 5, TimeSpan.FromHours(1)));
            options.AddPolicy(Upload, ctx => Window(CallerOrIp(ctx), 20, TimeSpan.FromHours(1)));
            options.AddPolicy(Riot, ctx => Window(CallerOrIp(ctx), 10, TimeSpan.FromMinutes(1)));

            options.OnRejected = async (context, ct) =>
            {
                var response = context.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;

                var message = "Too many requests. Try again later.";
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
                    response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
                    message = seconds < 120
                        ? $"Too many requests. Try again in {seconds} seconds."
                        : $"Too many requests. Try again in {(int)Math.Ceiling(seconds / 60.0)} minutes.";
                }

                await response.WriteAsJsonAsync(new ErrorResponse(message), ct);
            };
        });

    private static RateLimitPartition<string> Window(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            QueueLimit = 0,
        });

    private static string ClientIp(HttpContext ctx) => ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    // Logged-in callers are limited per account, so users behind one IP don't share a budget.
    private static string CallerOrIp(HttpContext ctx) =>
        ctx.User.Identity?.IsAuthenticated == true ? "user:" + ctx.User.Identity.Name : "ip:" + ClientIp(ctx);
}
