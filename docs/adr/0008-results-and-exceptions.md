# 8. Results for refusals, exceptions for accidents

## Context

"There is not enough money in the wallet" is not an error in the program. It is one of the normal answers to
a payment, and whoever calls the use case should be reminded to deal with it.

## Decision

Everything that can be refused returns a `Result` or a `Result<T>`, with an `Error` that has a stable code.
Exceptions are for what nobody expects: a lost connection, a bug.

The pipeline relies on this. A failed result rolls the transaction back, just as an exception does. Behaviors
create failures without reflection, through a static abstract interface member
(`IFailureFactory<TSelf>.Fail`). The API turns the type of an error into a status code in one place,
`ResultExtensions`, and answers with problem details (RFC 9457).

## Alternatives

Exceptions for everything need less code in the handlers. But then a method's signature does not tell what
can go wrong, and a refusal looks like a failure in every log and dashboard.

## Consequences

Handlers contain a few lines of `if (x.IsFailure) return x.Error;`. An architecture test makes sure that every
request returns a result.
