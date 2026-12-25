using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentValidation;
using Mizan.Banking.Domain.Payouts;
using Mizan.Gateway;
using Mizan.Ledger.Domain.Transactions;
using Mizan.Notifications.Domain;
using Mizan.Risk.Domain.Rules;

namespace Mizan.ArchitectureTests;

/// <summary>
/// The server speaks in codes and the interface turns them into sentences. These tests connect the two,
/// so a new error or a new screen cannot reach the user untranslated.
/// </summary>
public sealed partial class TranslationTests
{
    private static readonly string WebRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");

    private static readonly Dictionary<string, string> Turkish = Read("tr");
    private static readonly Dictionary<string, string> English = Read("en");

    private static readonly string Scripts = string.Concat(
        Directory.GetFiles(Path.Combine(WebRoot, "js"), "*.js", SearchOption.AllDirectories).Select(File.ReadAllText));

    [Fact]
    public void Both_languages_have_the_same_texts() =>
        Turkish.Keys.ShouldBe(English.Keys, ignoreOrder: true);

    [Fact]
    public void Both_languages_fill_in_the_same_values() =>
        Turkish.Keys.Where(key => !Placeholders(Turkish[key]).SetEquals(Placeholders(English[key]))).ShouldBeEmpty();

    /// <summary>Compares in both directions: nothing is missing, and nothing is left over.</summary>
    [Fact]
    public void There_is_a_text_for_everything_the_server_can_say_and_the_screens_ask_for()
    {
        string[] needed =
        [
            .. ErrorCodes().Concat(ValidationCodes()).Concat(Find(CodePattern())).Select(code => $"error.{code}"),
            $"error.{ServiceUnavailable.Code}",
            .. Enum.GetNames<NotificationKind>().Select(kind => $"notification.{kind}"),
            .. Enum.GetNames<Pattern>().Select(pattern => $"pattern.{pattern}"),
            .. Enum.GetNames<RejectionReason>().Select(reason => $"reason.{reason}"),
            .. Enum.GetNames<TransactionType>().Select(type => $"transaction.{type}"),
            .. Currency.Supported.Select(currency => $"currency.{currency.Code}"),
            .. Find(KeyPattern()),
        ];

        Turkish.Keys.ShouldBe(needed.Distinct(), ignoreOrder: true);
    }

    /// <summary>The codes of all errors that are declared anywhere, in fields or in methods.</summary>
    private static IEnumerable<string> ErrorCodes()
    {
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

        var catalogues = Assemblies.All
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.Name.EndsWith("Errors", StringComparison.Ordinal))
            .ToList();

        var constants = catalogues.SelectMany(type => type.GetFields(Declared)).Select(field => (Error)field.GetValue(null)!);
        var withDetails = catalogues
            .SelectMany(type => type.GetMethods(Declared))
            .Select(method => (Error)method.Invoke(null, [.. method.GetParameters().Select(Sample)])!);

        return constants.Concat(withDetails).Append(new ValidationError([])).Select(error => error.Code);
    }

    private static object Sample(ParameterInfo parameter) => parameter.ParameterType switch
    {
        var type when type == typeof(Money) => Money.Of(1, Currency.Try),
        var type when type == typeof(Currency) => Currency.Try,
        var type => throw new NotSupportedException($"Add a sample {type.Name} here."),
    };

    /// <summary>The codes of all validation rules. A rule without a code of its own has the name of its validator.</summary>
    private static IEnumerable<string> ValidationCodes() =>
        from type in Assemblies.All.SelectMany(assembly => assembly.GetTypes())
        where type.IsAssignableTo(typeof(IValidator)) && type is { IsAbstract: false, ContainsGenericParameters: false }
        let validator = (IValidator)Activator.CreateInstance(type)!
        from rule in validator.CreateDescriptor().Rules
        from component in rule.Components
        select component.ErrorCode ?? component.Validator.Name;

    private static IEnumerable<string> Find(Regex pattern) =>
        pattern.Matches(Scripts).Select(match => match.Groups[1].Value);

    private static HashSet<string> Placeholders(string text) =>
        [.. PlaceholderPattern().Matches(text).Select(match => match.Value)];

    private static Dictionary<string, string> Read(string language) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(
            File.ReadAllText(Path.Combine(WebRoot, "i18n", $"{language}.json")))!;

    [GeneratedRegex(@"\{\w+\}")]
    private static partial Regex PlaceholderPattern();

    /// <summary>A text that a screen shows, as in t('wallet.copy').</summary>
    [GeneratedRegex(@"\bt\('([^']+)'")]
    private static partial Regex KeyPattern();

    /// <summary>An error that the interface raises itself, as in 'Network.Unreachable'.</summary>
    [GeneratedRegex(@"'([A-Z]\w+\.[A-Z]\w+)'")]
    private static partial Regex CodePattern();
}
