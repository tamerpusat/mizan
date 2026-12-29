using Mizan.UseCases;

namespace Mizan.Banking.Application.Statements.RequestStatement;

/// <summary>Asks the bank at once, instead of waiting until the day is over.</summary>
internal sealed record RequestStatementCommand : ICommand;
