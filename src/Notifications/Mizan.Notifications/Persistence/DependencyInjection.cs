using Mizan.Database;
using Mizan.Notifications.Domain;

namespace Mizan.Notifications.Persistence;

internal static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString) =>
        services
            .AddDatabase("notifications", connectionString)
            .AddMigrationsFrom(typeof(DependencyInjection).Assembly)
            .AddScoped<INotificationRepository, NotificationRepository>();
}
