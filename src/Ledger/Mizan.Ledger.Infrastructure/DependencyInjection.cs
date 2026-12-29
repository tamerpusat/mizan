using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Mizan.Ledger.Application.Auth;
using Mizan.Ledger.Application.Messages;
using Mizan.Ledger.Infrastructure.Bank;
using Mizan.Ledger.Infrastructure.Security;
using Mizan.Messaging;

namespace Mizan.Ledger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string brokerConnectionString)
    {
        services.AddOptions<TokenSigningOptions>()
            .BindConfiguration(TokenSigningOptions.Section)
            .ValidateDataAnnotations()
            .Validate(
                options => TokenSigningKey.IsUsable(options.SigningKey),
                "Tokens:SigningKey is not a private key for the curve P-256 (PKCS #8 in Base64).")
            .ValidateOnStart();
        services.AddSingleton<TokenSigningKey>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();

        // The others ask this service for the key. It does not need to ask itself.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<TokenSigningKey>((options, key) =>
                options.TokenValidationParameters.IssuerSigningKey = key.PublicKey);

        services.AddOptions<BankOptions>()
            .BindConfiguration(BankOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton(provider =>
            new ClockTolerance(provider.GetRequiredService<IOptions<BankOptions>>().Value.ClockTolerance));

        // One at a time: every message is about a wallet that its owner may want to use at the same moment.
        services.AddMessaging("ledger", brokerConnectionString)
            .AddOutbox()
            .AddInbox(typeof(EventPublisher).Assembly, atOnce: 1);

        return services;
    }
}
