using Microsoft.Extensions.DependencyInjection;
using Mizan.Application.Abstractions.Security;
using Mizan.Infrastructure.Outbox;
using Mizan.Infrastructure.Security;

namespace Mizan.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();

        services.AddHostedService<OutboxWorker>();
        services.AddHostedService<OutboxMonitor>();

        return services;
    }
}
