using GSS.Application.DTOs;
using GSS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;

namespace GSS.Api.Endpoints;
public static class SessionEndpoints
{
    public static void MapSessionEndpoints(this IEndpointRouteBuilder routes)
    {
        var versionSet = routes.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1, 0))
            .Build();

        var group = routes.MapGroup("/sessions")
            .WithApiVersionSet(versionSet)
            .HasApiVersion(new ApiVersion(1, 0));

        group.MapPost("/start", HandleStartSession)
            .WithName("StartSession")
            .WithOpenApi()
            .Produces<StartSessionResponse>(StatusCodes.Status201Created)
            .HasApiVersion(new ApiVersion(1, 0));

        group.MapGet("/{sessionId}", HandleGetSession)
            .WithName("GetSession")
            .WithOpenApi()
            .Produces<SessionDto>(StatusCodes.Status200OK)
            .HasApiVersion(new ApiVersion(1, 0));
    }

    private static async Task<IResult> HandleStartSession([FromBody] StartSessionRequest req, HttpContext http, ISessionService svc, CancellationToken ct)
    {
        var correlationId = http.Items["X-Correlation-ID"]?.ToString()
            ?? http.Request.Headers["X-Correlation-ID"].ToString()
            ?? Guid.NewGuid().ToString();

        var result = await svc.StartSessionAsync(req, correlationId, ct);
        return Results.Created($"/sessions/{result.SessionId}", result);
    }

    private static async Task<IResult> HandleGetSession(string sessionId, HttpContext http, ISessionService svc, CancellationToken ct)
    {
        var (session, cacheHit) = await svc.GetSessionAsync(sessionId, ct);
        if (session is null) return Results.NotFound();

        http.Response.Headers["X-Cache"] = cacheHit ? "Hit" : "Miss";
        return Results.Ok(session);
    }
}