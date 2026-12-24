# 7. Tell the rest of the system through a transactional outbox

## Context

After a transfer, the recipient should be told. If the payment did this itself, a failing notification could
stop a payment. If it happened after the commit, a crash in between would lose it.

## Decision

Aggregates raise domain events. The repository stores them in the table `outbox_messages`, in the transaction
that saves the aggregate. A background worker takes up to a hundred messages with `FOR UPDATE SKIP LOCKED`, runs
their handlers and deletes the messages, again in one transaction.

- A payment wakes the worker of its own instance. Every worker also looks once a second, for messages that have to
  be tried again and for those of an instance that has died.
- Any number of instances can run the worker, and no message is handled by two of them at once.
- When a handler fails, a savepoint undoes what the whole group has written. The worker then tries each half, and
  the halves of a half, until it knows which message is to blame. That one is tried again after 2, 4, 8, … seconds.
- After eight attempts it is set aside with its last error, for a person to look at.

## Alternatives

A message broker such as RabbitMQ or Kafka would be another system to run, and would not remove the need for
an outbox: the broker and the database cannot commit together. The outbox is also the place where a broker
could be plugged in later.

## Consequences

What handlers write to this database happens exactly once. A handler that calls another system would have to cope
with calling it twice: when one message of a group fails, the handlers of the others run again.
