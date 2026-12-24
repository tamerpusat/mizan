using Microsoft.Extensions.Options;
using Mizan.Risk.Domain.Rules;

namespace Mizan.Risk;

internal static class RuleRegistration
{
    /// <summary>A new rule only has to be added here.</summary>
    public static IServiceCollection AddRules(this IServiceCollection services)
    {
        services.AddOptions<Thresholds>().BindConfiguration("Rules").ValidateDataAnnotations().ValidateOnStart();

        return services
            .AddSingleton(provider => provider.GetRequiredService<IOptions<Thresholds>>().Value)
            .AddSingleton<IRule, PassThroughRule>()
            .AddSingleton<IRule, ManySendersRule>()
            .AddSingleton<IRule, SplittingRule>()
            .AddSingleton<RuleBook>();
    }
}
