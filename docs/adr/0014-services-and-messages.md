# 14. Services tell each other what has happened

## Context

Telling people about a payment is a different trade from booking it, and so is looking for suspicious ones. They change
for other reasons, they may come a moment later, and they must never be able to stop a payment. As long as all of it is
in one application, one mistake in any of it can take the ledger down.

## Decision

**A service for each trade, with a database of its own.** So far, these are the notifications and the search for
[suspicious wallets](0016-suspicious-wallets.md). The ledger stays in one piece, because everything in it has to be true at
the same moment: balances, entries, limits and idempotency keys share one transaction. What is allowed to be true a
moment later may live somewhere else.

**The ledger says what has happened, and does not know who listens.** It sends events such as
`ledger.events.money-transferred.v1`. [RabbitMQ](https://www.rabbitmq.com) keeps them until the listeners have them.

```mermaid
flowchart LR
    subgraph Ledger
        payment[Payment] --> outbox[(Outbox)]
    end
    subgraph Notifications
        inbox[(Inbox)] --> handler[Handler]
    end
    outbox --> broker[RabbitMQ] --> inbox
```

- **Nothing gets lost.** The payment and the message about it are saved in one transaction
  ([record 7](0007-transactional-outbox.md)). The message is deleted when the broker has confirmed that it is on its
  disk, and the broker deletes it when the receiver has confirmed that it is in its inbox.
- **Nothing happens twice.** A connection can break before a confirmation arrives, and then a message comes again. The
  inbox remembers the ids of a week. A handler writes to the same database, and in the same transaction the message is
  marked as handled.
- **One bad message does not hold up the others.** It is tried again after 2, 4, 8, … seconds, and set aside after
  eight attempts, for a person to look at. A hundred messages share a transaction. If one of them fails, a savepoint
  undoes what all of them have written, and each half is tried again, until it is clear which one is to blame.
- **The order is not promised.** With several workers, one message can overtake another. So every message says when it
  happened, and the receivers go by that.
- **What there is on the broker stands in one file**,
  [`definitions.json`](../../ops/rabbitmq/definitions.json): which queues exist, what goes into which, and who may send
  or read what. The services cannot change any of it. A test compares the file with the code, so a message cannot
  end up nowhere because of a typing mistake.
- **Every service describes a message in its own words**, with no more than it needs. A shared class would force
  all of them to be deployed together. [Record 15](0015-contract-tests.md) is about what takes its place.

All of this is in one building block, [`Mizan.Messaging`](../../src/BuildingBlocks/Mizan.Messaging). A service
registers its handlers, and does not have to know about any of it.

## Alternatives

- **HTTP calls** from the ledger to the others would be simpler to begin with. But then it would have to know all of
  them, wait for them, and try again when one of them is away.
- **Kafka** keeps every message for good, and can pass on many more of them. Nobody here has to read the past again,
  because the ledger itself is the past. And hundreds of messages per second are few for either of them.
- **A library** such as MassTransit brings an outbox and an inbox along. Its present version needs a commercial
  licence, as MediatR does ([record 2](0002-mediatr-12.md)). And here one can read how it works.
- **One database for all services** would make messages unnecessary. But then every service could be broken by
  a change that another one makes to its tables.

## Consequences

- When a service or the broker is away, payments go on. What the others have missed waits for them. The end-to-end
  tests take the notifications away from a customer, and pay.
- There is one more system to run, and there are more places where a message can be stuck. An alert watches each of
  them, and the [runbook](../runbook.md) says what to do.
- For a moment, the notification of a payment may be missing while the balance has already changed.
- Every payment needs more processor time, because more processes touch it. [Record 12](0012-load-test.md) says how much.
  In return, each of them can have as much of it as it is worth: when time is short, payments go first, and the news waits.
