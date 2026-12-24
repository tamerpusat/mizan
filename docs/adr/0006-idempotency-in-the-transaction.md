# 6. Save the idempotency key in the transaction of the payment

## Context

When a connection breaks during a payment, the client cannot know whether the money has moved. If it does
nothing, the payment may be missing. If it tries again, the payment may happen twice.

## Decision

A client sends an `Idempotency-Key` with every payment, and the same one when it tries again. The pipeline
behavior stores the key and the response in the transaction that moves the money, so one never exists without
the other.

- The same key again returns the stored response.
- Two requests with the same key at the same time: the second one waits at the unique index until the first
  has committed, and then gets the same response.
- The same key for a different payment is refused. A fingerprint of the request tells them apart.
- A payment that is refused is rolled back together with its key. The client can use it again once the cause
  is gone.

## Alternatives

Storing keys in Redis is common and fast, but the key and the payment would then be saved in two systems that
can fail separately, which is the very problem the key is supposed to solve.

## Consequences

One more insert per payment. Keys are never deleted so far. A nightly job should remove old ones before the
table gets large.
