namespace Mizan.Risk.Domain.Rules;

/// <summary>What a rule has found, with the figures that show it.</summary>
/// <param name="Pattern">What makes the wallet suspicious.</param>
/// <param name="IsUrgent">Whether the money would be gone by the time that somebody has looked at it.</param>
/// <param name="Received">How much money the wallet has received, if that matters.</param>
/// <param name="Sent">How much money it has sent, if that matters.</param>
/// <param name="Count">How many senders or payments there were, if that matters.</param>
internal sealed record Finding(Pattern Pattern, bool IsUrgent, decimal? Received, decimal? Sent, int? Count);
