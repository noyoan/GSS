using Asp.Versioning;
using FluentValidation;
using GSS.Application.Interfaces;
using GSS.Application.Validators;
using GSS.Infrastructure;
using GSS.Infrastructure.Logging;
using GSS.Infrastructure.Persistence;
using GSS.Infrastructure.Services;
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

        builder.Services.AddValidatorsFromAssemblyContaining<StartSessionRequestValidator>();

        builder.Services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
        });

        var conn = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=gss;Username=postgres;Password=postgres";
        builder.Services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(conn);
        });

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        return builder;
    }
}
