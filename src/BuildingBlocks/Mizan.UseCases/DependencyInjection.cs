using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Mizan.UseCases.Behaviors;
using Mizan.UseCases.Diagnostics;

namespace Mizan.UseCases;

public static class DependencyInjection
{
    /// <summary>Finds the handlers and validators of a service, and puts the same pipeline in front of all of them.</summary>
    public static IServiceCollection AddUseCases(this IServiceCollection services, Assembly assembly)
    {
        services.AddSingleton<UseCaseMetrics>();
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(assembly);

            // The order matters: the first one registered is the outermost.
            configuration.AddOpenBehavior(typeof(TelemetryBehavior<,>));
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
            configuration.AddOpenBehavior(typeof(TransactionBehavior<,>));
            configuration.AddOpenBehavior(typeof(IdempotencyBehavior<,>));
        });

        return services;
    }
}
