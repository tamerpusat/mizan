using Mizan.UseCases;

namespace Mizan.Risk.Application.DecideCase;

/// <param name="CaseId">Which case.</param>
/// <param name="IsSuspicionRight">Whether the wallet has to stay frozen, or can be used.</param>
internal sealed record DecideCaseCommand(Guid CaseId, bool IsSuspicionRight) : ICommand;
