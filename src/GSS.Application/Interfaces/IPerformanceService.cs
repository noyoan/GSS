using GSS.Application.DTOs;

namespace GSS.Application.Interfaces;
public interface IPerformanceService
{
    Task<PerfTestResult> PerfTestAsync(int iterations, CancellationToken cancellationToken = default);
}