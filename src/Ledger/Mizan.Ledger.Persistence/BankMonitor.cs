using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mizan.Database;
using Mizan.UseCases.Diagnostics;
using Mizan.Workers;

namespace Mizan.Ledger.Persistence;

/// <summary>Looks whether the bank and the ledger agree, and whether the bank has said anything lately.</summary>
internal sealed class BankMonitor : PeriodicReading<BankAgreement>
{
    public BankMonitor(IServiceScopeFactory scopes, IMeterFactory meters, TimeProvider clock, ILogger<BankMonitor> logger)
        : base(scopes, clock, logger)
    {
        var meter = meters.Create(Telemetry.Name);
        meter.CreateObservableGauge(
            "mizan.bank.differences",
            () => Report(agreement => agreement.Unexplained),
            unit: "{payment}",
            description: "Payments about which the bank and the ledger do not say the same, and that nobody has explained.");
        meter.CreateObservableGauge(
            "mizan.bank.silence",
            () => Report(agreement => AgeOf(agreement.KnownUntil)),
            unit: "s",
            description: "How much time has passed since the end of the latest statement of the bank.");
    }

    /// <summary>Whatever is different now was different a moment ago as well, and nobody has to hurry because of it.</summary>
    protected override TimeSpan Interval => TimeSpan.FromMinutes(1);

    protected override Task<BankAgreement> ReadAsync(IServiceProvider services, CancellationToken cancellationToken) =>
        services.GetRequiredService<DbSession>()
            .QuerySingleAsync<BankAgreement>(Sql.Bank.GetAgreement, new { }, cancellationToken);
}

internal sealed record BankAgreement(long Unexplained, DateTimeOffset KnownUntil);
