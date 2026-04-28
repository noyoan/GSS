using GSS.Application.DTOs;
using GSS.Application.Interfaces;

namespace GSS.Api.Endpoints;
public static class DiagnosticsEndpoints
{
    public static void MapDiagnosticsEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/diagnostics");

        group.MapGet("/perf-test", HandlePerfTest)
        .WithName("PerfTest")
        .WithOpenApi()
        .Produces<PerfTestResult>(StatusCodes.Status200OK);
    }

    private static async Task<IResult> HandlePerfTest(int iterations, ISessionService svc, CancellationToken ct)
    {
        var result = await svc.PerfTestAsync(iterations, ct);
        return Results.Ok(result);
    }
}