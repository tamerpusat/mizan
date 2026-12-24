using Mizan.Gateway;
using Mizan.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services
    .AddConnectionLimit(builder.Configuration)
    .AddSignInLimit(builder.Configuration)
    .AddProblemDetails(options => options.CustomizeProblemDetails = ServiceUnavailable.Explain)
    .AddTelemetryExport("gateway", builder.Configuration)
    .AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSecurityHeaders();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();

app.MapHealth();
app.MapServiceHealth();
app.MapReverseProxy();
if (app.Environment.IsDevelopment())
{
    app.MapApiReference();
}

await app.RunAsync();
