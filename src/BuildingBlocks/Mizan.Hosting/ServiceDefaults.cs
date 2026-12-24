using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Mizan.Hosting.Security;
using Mizan.UseCases;

namespace Mizan.Hosting;

/// <summary>What every service does in the same way. Its own start-up code only says what is special about it.</summary>
public static class ServiceDefaults
{
    /// <param name="builder">The application that is being built.</param>
    /// <param name="name">Under which name the service reports what it does.</param>
    public static void AddServiceDefaults(this WebApplicationBuilder builder, string name)
    {
        var services = builder.Services;

        services.AddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();

        services.AddProblemDetails();
        services.AddOpenApi();

        // Answers malformed JSON with 400 in every environment, instead of throwing in development.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

        services.AddTokenValidation();
        services.AddOverloadProtection(builder.Configuration);
        services.AddTelemetryExport(name, builder.Configuration);
    }

    public static void UseServiceDefaults(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapHealth();
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }
    }
}
