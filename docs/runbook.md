# Runbook

What to do when one of the [alerts](../ops/prometheus/alerts.yaml) goes off. Start with the dashboard *Mizan* and
set it to the time when the alert began. The red lines in its charts are alerts.

The most important question first: **can money be lost?** No. A payment is one database transaction. Either all
of it happened or nothing, whatever breaks around it. To see that the books still balance, sign in to the
application as an operator.

## PaymentsFail

More than one payment in a hundred ends with an exception. The customer sees an error and can try again: the
failed payment was rolled back together with its idempotency key.

1. Look at *HTTP answers*. If everything fails and not only payments, the cause is probably the database. Go on
   with [ApplicationIsSilent](#applicationissilent).
2. In Grafana, open *Explore*, choose *Tempo* and search for
   `{ name = "TransferMoneyCommand" && status = error }`. The span contains the exception.
3. If it began with a new version, go back to the one before.

## PaymentsAreSlow

One payment in twenty takes longer than half a second.

1. In *How long a payment takes*, click on a dot that is high up. It leads to the trace of that payment, and the
   trace shows which statement took the time.
2. If it is `Wallets.GetForUpdate`, the payments wait for each other: many of them concern the same wallet, for
   example that of a shop during a sale. That is by design, and it is over when the rush is over.
3. If all statements are slow, look at the database: its load, and whether a backup or a migration is running.
4. If the statements are fast and there are gaps between them, look at *Processor*. Add an instance.

## NewsIsStuck

An event has been waiting for more than a minute and nobody has tried to handle it. Payments still work, but
their recipients are not told. Nothing is lost, everything is delivered later.

1. Look at *News that is still waiting*. If the line rises steadily, the workers are too slow for this many
   payments. Add an instance: any number of workers can share the outbox.
2. If they have stopped completely, look in the log for `The outbox could not be processed`.
3. Somebody may be holding a lock:

   ```sql
   SELECT pid, state, now() - xact_start AS since, left(query, 80) AS query
   FROM pg_stat_activity
   WHERE datname = 'mizan' AND xact_start < now() - interval '1 minute';
   ```

## NewsWasGivenUp

An event failed eight times within about four minutes and was set aside. The others go on.

1. See what it was and why it failed:

   ```sql
   SELECT id, type, occurred_at, last_error FROM outbox_messages WHERE given_up_at IS NOT NULL;
   ```

2. When the cause is gone, let the workers try again:

   ```sql
   UPDATE outbox_messages SET attempts = 0, next_attempt_at = now(), given_up_at = NULL
   WHERE given_up_at IS NOT NULL;
   ```

Customers are not told twice, even if the event had been handled in part.

## ConnectionsRunOut

An instance has used more than 80% of its database connections for two minutes. When all are in use, requests
wait for one, and after 15 seconds they fail.

1. Look at *Time per statement*. If it went up at the same time, that is the cause and not the number of
   connections: see [PaymentsAreSlow](#paymentsareslow).
2. If there simply is more to do than usual, add an instance. All pools together must stay below
   `max_connections` of PostgreSQL.

## ApplicationIsSilent

No instance reports what is waiting in the outbox. Every instance does that every ten seconds, unless it is
gone or cannot reach the database.

1. Ask one of them: `/health/live` says whether it runs, `/health/ready` whether it reaches the database.
2. If it runs and does not reach the database, look there first.
3. If both are fine, the reports do not arrive: look at `OTEL_EXPORTER_OTLP_ENDPOINT` and at the collector.
