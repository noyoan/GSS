using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace GSS.Api.Middleware;
public sealed class CorrelationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationMiddleware> _logger;
    private const string HeaderName = "X-Correlation-ID";

    public CorrelationMiddleware(RequestDelegate next, ILogger<CorrelationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var vals) && !string.IsNullOrWhiteSpace(vals)
            ? vals.ToString()
            : Guid.NewGuid().ToString();

        context.Items[HeaderName] = correlationId;
        context.Response.OnStarting(() =>
        {
            if (!context.Response.Headers.ContainsKey(HeaderName))
            {
                context.Response.Headers.Add(HeaderName, correlationId);
            }
            return Task.CompletedTask;
        });

        using (_logger.BeginScope("{CorrelationId}", correlationId))
        {
            context.TraceIdentifier = correlationId;
            await _next(context);
        }
    }
}
