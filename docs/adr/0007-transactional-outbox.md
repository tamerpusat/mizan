# 7. Tell the rest of the system through a transactional outbox

## Context

After a transfer, the recipient should be told. If the payment did this itself, a failing notification could
stop a payment. If it happened after the commit, a crash in between would lose it.

## Decision

Aggregates raise domain events. The repository turns them into messages, and stores these in the table
`messaging.outbox`, in the transaction that saves the aggregate. A background worker takes up to a hundred of them with
`FOR UPDATE SKIP LOCKED`, hands them over, and deletes them, again in one transaction.

- A payment wakes the worker of its own instance. Every worker also looks once a second, for messages of an instance
  that has died.
- Any number of instances can run the worker, and no message is handled by two of them at once.

At first, the worker ran the handlers itself, because sender and receiver were the same application. Now it hands the
messages to a broker, which takes them to other services. [Record 14](0014-services-and-messages.md) tells what happens
there.

## Alternatives

A message broker alone does not remove the need for an outbox: the broker and the database cannot commit together. If
the message went to the broker first, it might report a payment that is then rolled back. If it went there after the
commit, a crash in between would lose it.

## Consequences

A message is sent at least once, and sometimes twice: when the worker dies after it has handed the message over, and
before it could delete it. Whoever receives it has to cope with that.
