using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Mizan.Hosting.Security;

/// <summary>Every service checks the token itself. None of them trusts that somebody before it has done so.</summary>
public static class TokenValidation
{
    public static IServiceCollection AddTokenValidation(this IServiceCollection services)
    {
        services.AddOptions<TokenOptions>()
            .BindConfiguration(TokenOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.ConfigureOptions<Setup>();
        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.Operator, policy => policy.RequireRole(TokenClaims.Operator));

        return services;
    }

    private sealed class Setup(IOptions<TokenOptions> tokenOptions) : IConfigureNamedOptions<JwtBearerOptions>
    {
        public void Configure(string? name, JwtBearerOptions options)
        {
            var tokens = tokenOptions.Value;

            options.MetadataAddress = tokens.MetadataAddress!;
            options.RequireHttpsMetadata = tokens.RequireHttpsMetadata;

            // Keeps the claim names as they are in the token, instead of the long XML ones.
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = tokens.Issuer,
                ValidAudience = tokens.Audience,
                ValidAlgorithms = [SecurityAlgorithms.EcdsaSha256],
                RoleClaimType = TokenClaims.Role,
                ClockSkew = TimeSpan.FromSeconds(30),
            };
        }

        public void Configure(JwtBearerOptions options) => Configure(Options.DefaultName, options);
    }
}
