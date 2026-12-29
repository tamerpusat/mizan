# Runbook

What to do when one of the [alerts](../ops/prometheus/alerts.yaml) goes off. Start with the dashboard *Mizan* and
set it to the time when the alert began. The red lines in its charts are alerts.

The most important question first: **can money be lost?** No. A payment is one database transaction. Either all
of it happened or nothing, whatever breaks around it. To see that the books still balance, sign in to the
application as an operator.

The second one: **which service is it?** Most alerts say so. Only the ledger moves money. When any of the others is
out of order, payments go on, and what the others have missed is delivered to them later. Only what comes from a bank or
goes there waits until the service *banking* is back.

## PaymentsFail

More than one payment in a hundred ends with an exception. The customer sees an error and can try again: the
failed payment was rolled back together with its idempotency key.

1. Look at *HTTP answers*. If everything fails and not only payments, the cause is probably the database. Go on
   with [ServiceIsSilent](#serviceissilent).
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

## RequestsAreTurnedAway

For three minutes now, a service has answered more than one request in a hundred with 503. Each of its instances
works on 20 requests at once and lets 500 wait. Whoever comes then is turned away at once and asked to come back in
a second. That protects the others: they are served, and the instance does not collapse.

1. Look at *How long a payment takes* and *Time per statement*. If they went up first, something has become slow,
   and the requests pile up because of it. Go on with [PaymentsAreSlow](#paymentsareslow).
2. If not, there are simply more customers than usual. Add an instance. All connection pools together must stay
   below `max_connections` of PostgreSQL.
3. Only if the processors of the database still have something to give, let every instance do more at once:
   `Overload__RequestsAtOnce`, and with it `Maximum Pool Size`. On a busy database, this makes everybody wait longer.

## MessagesAreNotSent

A service has had something to say for more than a minute, and the broker has not got it. The message is safe in the
outbox of the service, and is sent as soon as that is possible.

1. Look in the log of the service. `The OutboxWorker was interrupted` means that the broker cannot be reached.
   `docker compose ps broker` says whether it runs. It stops taking messages when its disk or its memory is almost
   full, and says so at the top of its own page, http://localhost:15672.
2. `messages stay in the outbox … because the broker has no queue for them` means that a service sends something for
   which there is no binding in [definitions.json](../ops/rabbitmq/definitions.json). That happens when a new version
   is there before the new definitions are. Import them, and within a minute the messages are on their way.
3. If the log is quiet, somebody may be holding a lock in the database of the service:

   ```sql
   SELECT pid, state, now() - xact_start AS since, left(regexp_replace(query, '--[^\n]*\n', '', 'g'), 80) AS query
   FROM pg_stat_activity
   WHERE datname = current_database() AND xact_start < now() - interval '1 minute';
   ```

## NobodyListens

There is a queue at the broker that nobody takes messages out of. They are safe there, and wait.

1. If [ServiceIsSilent](#serviceissilent) went off as well, begin there: the service with the name of the queue is gone.
2. If it runs, look in its log for `The InboxReceiver was interrupted`. The reason is in the same place, for example
   a wrong password after it has been changed.

## MessagesAreNotHandled

A message has been in the inbox of a service for more than a minute, and nobody has tried to handle it.

1. Look at *Messages that are waiting*. If the line of the inboxes rises steadily, the workers are too slow for this
   many messages. Add an instance: any number of them can share an inbox.
2. If they have stopped completely, look in the log for `The InboxWorker was interrupted`.
3. Somebody may be holding a lock. The query in [MessagesAreNotSent](#messagesarenotsent) finds out who.

## MessagesWereGivenUp

A message failed eight times within about four minutes and was set aside. The others go on.

1. See what it was and why it failed, in the database of the service:

   ```sql
   SELECT id, name, occurred_at, last_error FROM messaging.inbox WHERE given_up_at IS NOT NULL;
   ```

2. When the cause is gone, let the service try again:

   ```sql
   UPDATE messaging.inbox SET attempts = 0, next_attempt_at = now(), given_up_at = NULL
   WHERE given_up_at IS NOT NULL;
   ```

Nothing happens twice because of that. What a failed attempt had written was rolled back.

## MessagesCannotBeRead

The broker has put a message aside, because the service for which it was meant could not even store it: it was not in
the form of a message, or the service broke down twenty times while it had it. Something is wrong with the sender.

1. On http://localhost:15672, open the queue `dead-letters` and choose *Get messages*. The header
   `x-first-death-queue` says where the message was going.
2. If it was not meant for anybody, remove it with *Purge messages*.
3. If it has to arrive after all, correct the cause, and then let the broker move everything back into the queue where it
   was going, here `notifications`:

   ```bash
   docker compose exec broker rabbitmq-plugins enable rabbitmq_shovel rabbitmq_shovel_management
   ```

   Now the page of the queue has a section *Move messages*.

## MoneyIsStuck

For half an hour, a bank has not said what has become of a withdrawal. The money has left the wallet of a customer and
has not arrived anywhere. It is not lost: the trial balance shows it as on its way, and the service *banking* asks the
bank again and again, always under the same reference, so the bank cannot pay twice.

1. Look at *What the bank answers*. If there are no answers, the log of the service says why:
   `docker compose logs banking | grep "gave no answer"`. When the bank is down or cannot be reached, nothing is left to
   do but to wait. Within five minutes after it is back, everything is on its way again.
2. `The bank has answered with 401` means that it does not accept our key any more. Set the new one:
   `Bank__ApiKey`.
3. If the bank does answer, it has the order and does not finish it. Find out which one it is, in the database of the
   service:

   ```sql
   SELECT id, status, amount, currency, requested_at, unanswered FROM payouts
   WHERE finished_at IS NULL ORDER BY requested_at LIMIT 20;
   ```

   The bank knows the transfer under this `id`. Ask it what is wrong.
4. **Never give the money back before the bank has confirmed that it will not pay.** If it only says so on the phone, tell
   the service what it would have reported. It does the rest, and the customer is told:

   ```sql
   INSERT INTO messaging.inbox (id, name, payload, occurred_at, received_at, next_attempt_at)
   VALUES (gen_random_uuid(), 'bank.events.transfer-rejected.v1', '{"reference": "THE ID"}', now(), now(), now());
   ```

## BankDisagrees

For ten minutes, the bank has not said the same as the ledger about a payment, and nobody has explained it. Nothing is
stopped because of that. Sign in to the application as an operator: *Bank reconciliation* shows which payments it is about, and
under which reference the bank knows them. What there is to do depends on what is different.

1. **The bank does not have this money.** Somebody can spend money that has never come, or that the bank had to give back.
   Ask the bank. If it is not going to get the money, *Take it back*, and the customer is told. If they have already spent it,
   that is refused. Then freeze the wallet, and find out how to get the money from them.
2. **This money has come to the bank, but it is not in the ledger.** If it belongs to a customer, the service *banking* has
   seen it on the statement as well, and has had it booked. If that has failed, there is another alert, and
   [MessagesWereGivenUp](#messagesweregivenup) says what to do. If it does not belong to a customer, somebody has sent it by
   mistake.
3. **This money has left the bank, but the ledger does not know about it.** Either it is a fee, or the bank has paid out a
   withdrawal that it had refused before, and the customer has got the money twice.
4. **The bank has not paid this money out**, although it has said so. The customer is still waiting for it.
5. **The bank has booked another amount.** Most of the time it has done the same thing twice.

If there is nothing to correct here, write down with *Explain* what you have found out. The alert ends, and whoever comes next
need not begin again. The difference stays in the list for as long as there is one, and the alert comes back if the amounts
change.

## NoStatementFromTheBank

For more than a day, nobody has compared the ledger with the books of the bank. The payments go on, but if something was wrong
with them, nobody would see it.

1. Sign in as an operator and choose *Ask the bank*. If it answers, everything is fine again, and all the nights that were
   missed have been made up for.
2. If it does not, the log says why: `docker compose logs banking | grep "gave no answer about 20"`. If it mentions *lines*,
   there is something wrong with the statement. Ask the bank to make a new one, because nobody can work with this one.
   Everything else is as with [MoneyIsStuck](#moneyisstuck).
3. If the bank has answered, but the page still says something else, a part of the statement has not arrived in the ledger. It
   does not compare anything before it has all of the lines. Its database says how many there are, and how many there should be:

   ```sql
   SELECT currency, lines, newest_lines FROM bank_accounts WHERE lines <> newest_lines;
   ```

   If there are too few, a message is still waiting, or was given up. Go on with
   [MessagesAreNotHandled](#messagesarenothandled) or [MessagesWereGivenUp](#messagesweregivenup), and the comparison goes on
   by itself. If there are too many, the bank has taken a line back that it had booked before. Ask which one it is.

## ConnectionsRunOut

An instance has used more than 90% of its database connections for two minutes. When all are in use, requests
wait for one, and after 15 seconds they fail. Being busy is not enough for that, because an instance has more
connections than it works on requests.

1. Compare `Maximum Pool Size` with `Overload__RequestsAtOnce`. The pool needs about ten more: for signing in, for
   the outbox and the inbox, and for the health checks.
2. If the numbers are right, something new keeps connections and does not give them back. This shows for how long,
   and which statement was the last on each:

   ```sql
   SELECT state, now() - state_change AS since, left(regexp_replace(query, '--[^\n]*\n', '', 'g'), 80) AS query
   FROM pg_stat_activity
   WHERE datname = current_database()
   ORDER BY since DESC;
   ```

3. Until it is found, restarting the instance helps.

## ServiceIsSilent

No instance of a service reports anything. With a database, every instance counts every ten seconds what is waiting
there, unless it is gone or cannot reach it. The gateway has none, and is silent only if it is gone.

1. Ask one of the instances: `/health/live` says whether it runs, `/health/ready` whether it reaches the database.
   `/health/services` on the gateway asks every service.
2. If it runs and does not reach the database, look there first.
3. If both are fine, the reports do not arrive: look at `OTEL_EXPORTER_OTLP_ENDPOINT` and at the collector.
