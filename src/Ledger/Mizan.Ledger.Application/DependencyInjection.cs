using Microsoft.Extensions.DependencyInjection;
using Mizan.Ledger.Application.Messages;
using Mizan.UseCases;

namespace Mizan.Ledger.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddUseCases(typeof(DependencyInjection).Assembly)
        .AddScoped<EventPublisher>();
}
