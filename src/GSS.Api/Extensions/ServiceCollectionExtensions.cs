using Asp.Versioning;
using FluentValidation;
using GSS.Api.BackgroundServices;
using GSS.Application.Interfaces;
using GSS.Application.Options;
using GSS.Application.Services;
using GSS.Application.Validators;
using GSS.Infrastructure;
using GSS.Infrastructure.Logging;
using GSS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GSS.Api.Extensions;
public static class ServiceCollectionExtensions
{
    public static WebApplicationBuilder ConfigureServicesAndLogging(this WebApplicationBuilder builder)
    {
        builder.UseSerilogConfigured();

        builder.Services.AddMemoryCache();
        builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
        builder.Services.AddScoped<ISessionService, SessionService>();
        builder.Services.AddScoped<IPerformanceService, PerformanceService>();
        builder.Services.AddScoped<IIdempotencyService, IdempotencyService>();

        builder.Services.AddHostedService<IdempotencyPruningService>();

        builder.Services.Configure<SessionCacheOptions>(builder.Configuration.GetSection("SessionCache"));

        builder.Services.AddValidatorsFromAssemblyContaining<StartSessionRequestValidator>();

        builder.Services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
        });

        var conn = builder.Configuration.GetConnectionString("DefaultConnectionDev")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        builder.Services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(conn);
        });

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        return builder;
    }
}
