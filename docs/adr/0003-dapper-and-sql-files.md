# 3. Dapper, with every statement in a `.sql` file

## Context

This application depends on what PostgreSQL does exactly: which rows are locked, in which order, and in which
transaction. Whoever reviews a change needs to see that.

## Decision

Repositories use Dapper. Every statement is in a file under `src/Ledger/Mizan.Ledger.Persistence/Sql`, embedded
into the assembly and reached by name through the class `Sql`. Dapper itself is only called by `DbSession`, which
adds the running transaction and the cancellation token to every statement.

Three tests make up for what a compiler cannot see:

- every statement is prepared against the migrated schema, so a renamed column breaks the build;
- every file is used;
- nothing but `DbSession` calls Dapper.

## Alternatives

**Entity Framework Core** saves a lot of typing in applications that mostly load and store objects. Here, the
interesting statements (`FOR UPDATE`, `SKIP LOCKED`, sums over a moving window) would be raw SQL anyway, next
to a change tracker that has to be kept from interfering. **SQL in C# strings** works, but editors do not
highlight it well, and it cannot be pasted into a database tool as it is.

## Consequences

Mapping rows to objects is written by hand. A statement can be read, explained and tuned without reading C#.
