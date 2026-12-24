# 5. Lock wallets before reading them, in a fixed order

## Context

Two transfers that read a balance of 100 at the same moment would both spend it.

## Decision

A command locks the wallets it is about to change with the statement that reads them:
`SELECT … ORDER BY id FOR UPDATE`. From then on, nobody else can change the balance, the status, or what the
wallet has sent today. All transactions lock in the order of the ids, so two transfers in opposite directions
cannot each wait for the other. The isolation level stays at PostgreSQL's default, READ COMMITTED.

Settlement accounts take part in every deposit. They store no balance and are not locked. Otherwise all
deposits in a currency would stand in line.

## Alternatives

- **Optimistic concurrency** (a version column, and trying again) is better when conflicts are rare and
  nothing may wait. But every command would need a loop around it, and a popular shop's wallet would conflict
  all the time.
- **SERIALIZABLE** gives the strongest guarantee with the least thought, and also makes every command cope
  with being cancelled and repeated.

## Consequences

Payments from the same wallet run one after the other. That is what they should do. `ConcurrencyTests` sends
transfers in opposite directions at once, and spends the same money from many connections.
