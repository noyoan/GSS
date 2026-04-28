using Microsoft.AspNetCore.Builder;
using Serilog;

namespace GSS.Infrastructure.Logging;
public static class SerilogSetup
{
    public static WebApplicationBuilder UseSerilogConfigured(this WebApplicationBuilder builder)
    {
        Log.Logger = new LoggerConfiguration()
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .ReadFrom.Configuration(builder.Configuration)
            .CreateLogger();

        builder.Host.UseSerilog();

        return builder;
    }
}
