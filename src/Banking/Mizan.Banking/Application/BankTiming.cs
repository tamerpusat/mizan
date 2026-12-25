namespace Mizan.Banking.Application;

/// <param name="Patience">
/// How long the bank has to report something on its own. Its reports can get lost, so after that it is asked.
/// </param>
internal sealed record BankTiming(TimeSpan Patience);
