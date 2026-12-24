# 1. Layers, with the data access layer in a project of its own

## Context

The rules about money are the most valuable part of this application, and should outlive every framework
around them. They have to be testable in milliseconds, without a database or a web server.

## Decision

The ledger, which knows these rules, consists of five projects. An arrow means "depends on".

```mermaid
flowchart LR
    Api --> Infrastructure --> Application
    Api --> Persistence --> Application
    Application --> Domain
```

- **Domain** decides: whether a transfer is allowed, what it does to both wallets, which entries it writes.
- **Application** has one folder per use case, with its command or query, its validator and its handler. It
  owns the interfaces that the outer layers implement.
- **Persistence** is the data access layer: repositories, SQL, migrations, the transaction.
- **Infrastructure** is everything else that is technical: tokens, password hashing, the outbox worker.
- **Api** translates between HTTP and the use cases.

What has nothing to do with money is in projects that every service can use: results and domain events
(`SharedKernel`), the pipeline around the use cases (`UseCases`), the connection to PostgreSQL (`Database`), and
everything about HTTP, tokens and measurements (`Hosting`).

`LayerTests` checks the arrows, so a wrong reference fails the build and not a review.

## Alternatives

One project with folders would be quicker to start with, but nothing would stop a handler from opening a
connection. Persistence could be a part of Infrastructure. It is separate because it is the part that grows
the most, and because this way it is easy to prove that nobody else talks to the database.

## Consequences

A new use case touches several projects. In return, `Mizan.Ledger.UnitTests` runs without a single container, and
the database could be replaced without touching a business rule.
