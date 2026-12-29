using Mizan.UseCases;

namespace Mizan.Ledger.Application.Operations.ExplainDifference;

/// <summary>Somebody has found out why the bank says something else than the ledger.</summary>
/// <param name="Reference">What it is about.</param>
/// <param name="Note">What they have found out.</param>
public sealed record ExplainDifferenceCommand(Guid Reference, string Note) : ICommand;
