using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Mizan.Api.Endpoints;
using Mizan.Api.Http;
using Mizan.Api.Startup;
using Mizan.Application;
using Mizan.Infrastructure;
using Mizan.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Mizan")
    ?? throw new InvalidOperationException("Set the connection string 'ConnectionStrings:Mizan'.");

builder.Services
    .AddApplication()
    .AddPersistence(connectionString)
    .AddInfrastructure()
    .AddApi(builder.Configuration)
    .AddTelemetryExport(builder.Configuration);

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.GetRequiredService<DatabaseMigrator>().MigrateAsync(CancellationToken.None);
}

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<OperatorSeeder>().SeedAsync(CancellationToken.None);
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSecurityHeaders();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapApi();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/docs");
}

await app.RunAsync();
