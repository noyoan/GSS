using Asp.Versioning;
using GSS.Application.DTOs;
using GSS.Application.Interfaces;

namespace GSS.Api.Endpoints;
public static class DiagnosticsEndpoints
{
    public static void MapDiagnosticsEndpoints(this IEndpointRouteBuilder routes)
    {
        var versionSet = routes.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1, 0))
            .Build();
        var group = routes.MapGroup("/diagnostics")
            .WithApiVersionSet(versionSet)
            .HasApiVersion(new ApiVersion(1, 0));

        group.MapGet("/perf-test", HandlePerfTest)
        .WithName("PerfTest")
        .WithOpenApi()
        .Produces<PerfTestResult>(StatusCodes.Status200OK)
        .HasApiVersion(new ApiVersion(1, 0));
    }

    private static async Task<IResult> HandlePerfTest(int iterations, IPerformanceService svc, CancellationToken ct)
    {
        var result = await svc.PerfTestAsync(iterations, ct);
        return Results.Ok(result);
    }
}