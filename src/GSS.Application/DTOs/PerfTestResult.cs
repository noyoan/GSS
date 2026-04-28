namespace GSS.Application.DTOs;
public sealed record PerfTestResult(int Iterations, long ElapsedMs, double AverageMs);
