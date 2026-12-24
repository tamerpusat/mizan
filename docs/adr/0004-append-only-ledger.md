# 4. An append-only ledger, guarded by the database itself

## Context

A balance that is only a number in a column cannot answer the question "why?". And a rule that only exists in
the application is broken by the first script that somebody runs against the database by hand.

## Decision

Money is booked twice, as accountants have done for centuries. A transaction has entries that add up to
zero: what one account loses, another one gains. Money from outside comes from a settlement account.

PostgreSQL enforces the rules, whoever is writing:

- triggers refuse `UPDATE`, `DELETE` and `TRUNCATE` on the ledger;
- a constraint trigger checks at commit that the entries of a transaction add up to zero;
- foreign keys that include the currency keep a transaction from mixing currencies;
- a unique column keeps a transaction from being reversed twice.

A mistake is put right by a second transaction that does the opposite, never by changing the first.

The balance of a wallet is stored as well, because adding up its history on every payment would get slower
every year. The trial balance compares both, for every wallet.

## Alternatives

Only storing balances is simpler, and leaves no trace. Event sourcing for the whole application would go
further than this, but then users and settings would have to be rebuilt from events too, for no benefit.

## Consequences

The tests that attack the ledger (`tests/Mizan.Ledger.IntegrationTests/Database`) use plain SQL, because that is
where the attack would come from. The database user of the application owns the tables, so it could still
drop the triggers. In production, migrations should run as a different user.
