using GSS.Api.Endpoints;
using GSS.Api.Extensions;
using GSS.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.ConfigureServicesAndLogging();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseGlobalExceptionHandler();

app.UseMiddleware<CorrelationMiddleware>();
app.UseMiddleware<IdempotencyMiddleware>();

app.MapSessionEndpoints();
app.MapDiagnosticsEndpoints();

app.Run();
