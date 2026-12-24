# 2. Stay on MediatR 12, the last free version

## Context

Every use case needs the same treatment: logging, validation, a transaction, idempotency. MediatR's pipeline
behaviors do this in one place each. Since version 13, MediatR has a dual licence, and commercial use beyond
its free tier has to be paid for. Version 12.5.0 is the last one under Apache 2.0.

## Decision

Use 12.5.0. `Directory.Packages.props` pins it, and Dependabot is told to ignore version 13 and later, so
that nobody changes the licence of this project by merging a routine update.

## Alternatives

- **Pay for a newer version**, or qualify for its free tier: reasonable for a company, but not a condition
  that a public example should impose on whoever copies it.
- **Write a mediator**: the application uses a small part of MediatR, which a hundred lines or so could
  replace. That is the way out if 12.5.0 ever becomes a problem. Until then, a library that every .NET
  developer knows is easier to read than a home-made one.

## Consequences

There will be no more fixes for this version. Requests and handlers are declared through the project's own
interfaces (`ICommand`, `IQuery`, `ICommandHandler`, …), so most of the code would not notice a replacement.
