using System.Collections.Concurrent;
using System.Text;
using System.Threading;
using GSS.Application.Services;
using GSS.Domain.Entities;
using GSS.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GSS.Api.Middleware;

public class IdempotencyMiddleware
{
    private const int ConcurrentInsertRetryDelayMs = 100;
    private readonly RequestDelegate _next;
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> KeyLocks = new();

    public IdempotencyMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IIdempotencyService idempotencyService)
    {
        // Only for write operations
        if (!IsWriteMethod(context.Request.Method))
        {
            await _next(context);
            return;
        }

        var idempotencyKey = context.Request.Headers["Idempotency-Key"].ToString();
        if (string.IsNullOrEmpty(idempotencyKey))
        {
            await _next(context);
            return;
        }

        context.Request.EnableBuffering();
        var requestBody = await ReadRequestBodyAsync(context.Request);
        var requestHash = IdempotencyHelper.ComputeSha256Hash(requestBody);

        var semaphore = KeyLocks.GetOrAdd(idempotencyKey, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(context.RequestAborted);
        try
        {
            var existing = await idempotencyService.GetByKeyAsync(idempotencyKey);

            if (existing != null)
            {
                if (existing.RequestHash != requestHash)
                {
                    context.Response.StatusCode = StatusCodes.Status409Conflict;
                    await context.Response.WriteAsync("{\"error\":\"Idempotency key used with different request\"}");
                    return;
                }

                context.Response.StatusCode = existing.StatusCode ?? 200;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(existing.ResponseBody ?? "{}");
                return;
            }

            var originalBody = context.Response.Body;
            using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            try
            {
                var newRequest = new IdempotencyRequest
                {
                    Id = Guid.NewGuid(),
                    Key = idempotencyKey,
                    RequestHash = requestHash,
                    CreatedAtUtc = DateTime.UtcNow
                };

                await idempotencyService.CreateAsync(newRequest);

                await _next(context);

                responseBody.Seek(0, SeekOrigin.Begin);
                var responseContent = await new StreamReader(responseBody).ReadToEndAsync();

                await idempotencyService.UpdateResponseAsync(idempotencyKey, responseContent, context.Response.StatusCode);

                responseBody.Seek(0, SeekOrigin.Begin);
                await responseBody.CopyToAsync(originalBody);
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                // Concurrent insert, check again
                var concurrent = await idempotencyService.GetByKeyAsync(idempotencyKey);

                if (concurrent != null)
                {
                    if (concurrent.RequestHash != requestHash)
                    {
                        context.Response.StatusCode = StatusCodes.Status409Conflict;
                        await context.Response.WriteAsync("{\"error\":\"Idempotency key used with different request\"}");
                        return;
                    }

                    await Task.Delay(ConcurrentInsertRetryDelayMs, context.RequestAborted);

                    // Re-query to get updated response
                    var updated = await idempotencyService.GetByKeyAsync(idempotencyKey);

                    if (updated?.ResponseBody != null)
                    {
                        context.Response.StatusCode = updated.StatusCode ?? 200;
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsync(updated.ResponseBody);
                        return;
                    }
                }

                context.Response.Body = originalBody;
                await _next(context);
            }
            finally
            {
                context.Response.Body = originalBody;
            }
        }
        finally
        {
            semaphore.Release();
        }
    }

    private static bool IsWriteMethod(string method)
    {
        return method is "POST" or "PUT" or "PATCH";
    }

    private static async Task<string> ReadRequestBodyAsync(HttpRequest request)
    {
        request.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync();
        request.Body.Seek(0, SeekOrigin.Begin);
        return body;
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        return ex.InnerException is Npgsql.PostgresException pgEx && pgEx.SqlState == "23505";
    }
}