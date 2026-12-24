# 7. Tell the rest of the system through a transactional outbox

## Context

After a transfer, the recipient should be told. If the payment did this itself, a failing notification could
stop a payment. If it happened after the commit, a crash in between would lose it.

## Decision

Aggregates raise domain events. The repository stores them in the table `outbox_messages`, in the transaction
that saves the aggregate. A background worker takes one message at a time with `FOR UPDATE SKIP LOCKED`, runs
its handlers and deletes the message, again in one transaction.

- Any number of instances can run the worker, and no message is handled by two of them at once.
- When a handler fails, a savepoint undoes what it wrote. The message is tried again after 2, 4, 8, … seconds.
- After eight attempts it is set aside with its last error, for a person to look at.

## Alternatives

A message broker such as RabbitMQ or Kafka would be another system to run, and would not remove the need for
an outbox: the broker and the database cannot commit together. The outbox is also the place where a broker
could be plugged in later.

## Consequences

News arrives up to a second late. What handlers write to this database happens exactly once. A handler that
calls another system would have to cope with calling it twice.
