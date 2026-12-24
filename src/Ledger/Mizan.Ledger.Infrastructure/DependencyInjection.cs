using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Mizan.Ledger.Application.Auth;
using Mizan.Ledger.Infrastructure.Outbox;
using Mizan.Ledger.Infrastructure.Security;

namespace Mizan.Ledger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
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

        services.AddHostedService<OutboxWorker>();
        services.AddHostedService<OutboxMonitor>();

        return services;
    }
}
