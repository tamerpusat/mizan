using Microsoft.Extensions.DependencyInjection;
using Mizan.Database;
using Mizan.Ledger.Application.Operations;
using Mizan.Ledger.Application.Wallets;
using Mizan.Ledger.Domain.Bank;
using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Users;
using Mizan.Ledger.Domain.Wallets;
using Mizan.Ledger.Persistence.Repositories;
using Mizan.UseCases;

namespace Mizan.Ledger.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddDatabase("ledger", connectionString);
        services.AddMigrationsFrom(typeof(DependencyInjection).Assembly);

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<ILedgerRepository, LedgerRepository>();
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();
        services.AddScoped<IWalletQueries, WalletQueries>();
        services.AddScoped<IOperationsQueries, OperationsQueries>();
        services.AddScoped<IBankBooks, BankBooks>();
        services.AddHostedService<BankMonitor>();

        return services;
    }
}
