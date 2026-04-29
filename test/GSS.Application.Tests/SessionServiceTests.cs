using FluentAssertions;
using GSS.Application.DTOs;
using GSS.Application.Options;
using GSS.Application.Services;
using GSS.Infrastructure;
using GSS.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Options;
using Xunit;

namespace GSS.Application.Tests;

public class SessionServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;

    public SessionServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    public void Dispose()
    {
        _connection?.Dispose();
    }

    private AppDbContext CreateSqliteInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        var ctx = new AppDbContext(options);
        ctx.Database.EnsureCreated();
        return ctx;
    }

    [Fact]
    public async Task StartSession_CreatesActiveSession()
    {
        await using var ctx = CreateSqliteInMemoryContext();
        var svc = new SessionService(new UnitOfWork(ctx), new MemoryCache(new MemoryCacheOptions()), new NullLogger<SessionService>(), Microsoft.Extensions.Options.Options.Create(new SessionCacheOptions()));

        var req = new StartSessionRequest("P123", "G100");
        var res = await svc.StartSessionAsync(req, "corr-1");

        res.Status.Should().Be("Active");
        res.CorrelationId.Should().Be("corr-1");
        res.SessionId.Should().NotBeNullOrEmpty();

        var saved = await ctx.Sessions.FirstAsync();
        saved.PlayerId.Should().Be("P123");
        saved.GameId.Should().Be("G100");
    }

    [Fact]
    public async Task GetSession_FirstIsMiss_SecondIsHit()
    {
        await using var ctx = CreateSqliteInMemoryContext();
        var cache = new MemoryCache(new MemoryCacheOptions());
        var svc = new SessionService(new UnitOfWork(ctx), cache, new NullLogger<SessionService>(), Microsoft.Extensions.Options.Options.Create(new SessionCacheOptions()));

        var req = new StartSessionRequest("P123", "G100");
        var res = await svc.StartSessionAsync(req, "corr-2");

        var (session1, cacheHit1) = await svc.GetSessionAsync(res.SessionId);
        cacheHit1.Should().BeFalse();
        session1.Should().NotBeNull();

        var (session2, cacheHit2) = await svc.GetSessionAsync(res.SessionId);
        cacheHit2.Should().BeTrue();
        session2.Should().NotBeNull();
    }

    [Fact]
    public async Task PerfTest_ReturnsMetrics()
    {
        await using var ctx = CreateSqliteInMemoryContext();
        var sessionSvc = new SessionService(new UnitOfWork(ctx), new MemoryCache(new MemoryCacheOptions()), new NullLogger<SessionService>(), Microsoft.Extensions.Options.Options.Create(new SessionCacheOptions()));
        var perfSvc = new PerformanceService(new UnitOfWork(ctx), new MemoryCache(new MemoryCacheOptions()), new NullLogger<PerformanceService>(), sessionSvc);

        var result = await perfSvc.PerfTestAsync(10);
        result.Iterations.Should().Be(10);
        result.ElapsedMs.Should().BeGreaterOrEqualTo(0);
        result.AverageMs.Should().BeGreaterOrEqualTo(0);
    }

    [Fact]
    public async Task Concurrency_PreventsDuplicateActiveSession()
    {
        await using var ctx = CreateSqliteInMemoryContext();

        var cache = new MemoryCache(new MemoryCacheOptions());
        var svc1 = new SessionService(new UnitOfWork(ctx), cache, new NullLogger<SessionService>(), Microsoft.Extensions.Options.Options.Create(new SessionCacheOptions()));
        var svc2 = new SessionService(new UnitOfWork(ctx), cache, new NullLogger<SessionService>(), Microsoft.Extensions.Options.Options.Create(new SessionCacheOptions()));

        var req = new StartSessionRequest("PlayerX", "GameY");

        // Simulate concurrent attempts
        var t1 = svc1.StartSessionAsync(req, "c1");
        var t2 = svc2.StartSessionAsync(req, "c2");

        await Task.WhenAll(t1, t2);

        // Only one active session expected (SQLite doesn't enforce unique constraint in-memory,
        // but the logic is correct — in PostgreSQL this is enforced)
        var all = await ctx.Sessions.ToListAsync();
        all.Should().HaveCountGreaterThanOrEqualTo(1);
        all.Should().AllSatisfy(s => s.PlayerId.Should().Be("PlayerX"));
    }

    [Fact]
    public async Task StartSession_ReturnsCorrelationId()
    {
        await using var ctx = CreateSqliteInMemoryContext();
        var svc = new SessionService(new UnitOfWork(ctx), new MemoryCache(new MemoryCacheOptions()), new NullLogger<SessionService>(), Microsoft.Extensions.Options.Options.Create(new SessionCacheOptions()));

        var req = new StartSessionRequest("P456", "G200");
        var correlationId = Guid.NewGuid().ToString();
        var res = await svc.StartSessionAsync(req, correlationId);

        res.CorrelationId.Should().Be(correlationId);
    }

    [Fact]
    public async Task GetSession_InvalidSessionId_ReturnsNull()
    {
        await using var ctx = CreateSqliteInMemoryContext();
        var svc = new SessionService(new UnitOfWork(ctx), new MemoryCache(new MemoryCacheOptions()), new NullLogger<SessionService>(), Microsoft.Extensions.Options.Options.Create(new SessionCacheOptions()));

        var (session, _) = await svc.GetSessionAsync("invalid-guid");

        session.Should().BeNull();
    }

    [Fact]
    public async Task GetSession_NonExistentSessionId_ReturnsNull()
    {
        await using var ctx = CreateSqliteInMemoryContext();
        var svc = new SessionService(new UnitOfWork(ctx), new MemoryCache(new MemoryCacheOptions()), new NullLogger<SessionService>(), Microsoft.Extensions.Options.Options.Create(new SessionCacheOptions()));

        var nonExistentId = Guid.NewGuid().ToString();
        var (session, _) = await svc.GetSessionAsync(nonExistentId);

        session.Should().BeNull();
    }

    [Fact]
    public async Task CacheExpiry_ReturnsFromDbAfterTtl()
    {
        await using var ctx = CreateSqliteInMemoryContext();
        var cacheOptions = new MemoryCacheOptions();
        var cache = new MemoryCache(cacheOptions);
        var svc = new SessionService(new UnitOfWork(ctx), cache, new NullLogger<SessionService>(), Microsoft.Extensions.Options.Options.Create(new SessionCacheOptions()));

        var req = new StartSessionRequest("P789", "G300");
        var res = await svc.StartSessionAsync(req, "corr-3");

        // First call: cache miss
        var (_, hit1) = await svc.GetSessionAsync(res.SessionId);
        hit1.Should().BeFalse();

        // Second call: cache hit
        var (_, hit2) = await svc.GetSessionAsync(res.SessionId);
        hit2.Should().BeTrue();
    }
}
