using Microsoft.Extensions.Configuration;
using Mizan.Ledger.Domain.Transactions;

namespace Mizan.ArchitectureTests;

/// <summary>What stands in the settings of one service, and depends on what another one can do.</summary>
public sealed class SettingsTests
{
    /// <summary>Otherwise nobody could look at the payments in a new currency, and all of them would be set aside.</summary>
    [Fact]
    public void The_risk_service_knows_what_is_a_lot_of_money_in_every_currency() =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "settings", "risk.json"))
            .Build()
            .GetSection("Rules:LargeAmounts")
            .GetChildren()
            .Select(amount => amount.Key)
            .ShouldBe(Currency.Supported.Select(currency => currency.Code), ignoreOrder: true);
}
