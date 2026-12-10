using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace EcoVision.API.Middleware;

// Protects internal endpoints (/api/v1/internal/*) with a shared X-Api-Key header.
public class ApiKeyMiddleware
{
    public const string HeaderName = "X-Api-Key";
    private const string InternalPathPrefix = "/api/v1/internal";

    private readonly RequestDelegate _next;
    private readonly IConfiguration _config;
    private readonly ILogger<ApiKeyMiddleware> _logger;

    public ApiKeyMiddleware(
        RequestDelegate next,
        IConfiguration config,
        ILogger<ApiKeyMiddleware> logger)
    {
        _next = next;
        _config = config;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        if (!ctx.Request.Path.StartsWithSegments(InternalPathPrefix, StringComparison.OrdinalIgnoreCase))
        {
            await _next(ctx);
            return;
        }

        var expectedKey = _config["InternalApiKey"];
        if (string.IsNullOrWhiteSpace(expectedKey) ||
            expectedKey.StartsWith("replace-", StringComparison.OrdinalIgnoreCase) ||
            expectedKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogError("InternalApiKey is missing or still set to the default placeholder.");
            ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await ctx.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal API key is not configured."
            });
            return;
        }

        if (!ctx.Request.Headers.TryGetValue(HeaderName, out var providedValues) ||
            string.IsNullOrWhiteSpace(providedValues.ToString()) ||
            !KeysMatch(expectedKey, providedValues.ToString()))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await ctx.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Invalid or missing API key."
            });
            return;
        }

        await _next(ctx);
    }

    private static bool KeysMatch(string expected, string provided)
    {
        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(provided));
        return CryptographicOperations.FixedTimeEquals(expectedHash, providedHash);
    }
}
