using Mizan.Database;
using Mizan.Risk.Application.GetOpenCases;
using Mizan.Risk.Application.Messages;
using Mizan.Risk.Domain.Cases;
using Mizan.Risk.Domain.Wallets;

namespace Mizan.Risk.Persistence;

internal static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString) =>
        services
            .AddDatabase("risk", connectionString)
            .AddMigrationsFrom(typeof(DependencyInjection).Assembly)
            .AddScoped<CommandPublisher>()
            .AddScoped<IWalletRepository, WalletRepository>()
            .AddScoped<ICaseRepository, CaseRepository>()
            .AddScoped<ICaseQueries, CaseQueries>();
}
