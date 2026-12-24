# 12. Look for the limit with a load test, and turn away what is beyond it

## Context

Nobody knew how many payments per second the application can take, or what happens after that. The first load test
told. With 200 payments per second, the news about them fell behind. With 280, the payments became slow. After that,
requests piled up until everybody waited for more than ten seconds. In one of two runs, the process then had no
file descriptors left for all the connections, and died.

## Decision

**The load test is part of the project.** [`load/`](../../load/README.md) lets hundreds of customers pay each other,
and checks every balance when they are done. It is written in Java, with Gatling.

**What it found has been changed**, one thing after the other, with a measurement after each:

| What the test showed | What is different now |
|---|---|
| A payment went to the database eleven times, eight of them while others waited for its locks | A statement whose result nobody waits for goes into a queue. The whole queue travels with the next query or with the commit. Of the eleven trips six are left, three of them with locks |
| PostgreSQL needed more time to plan the statements than to carry them out | They are prepared: every connection plans them once |
| A request kept its connection until it was finished, even while a password was hashed | Outside of a transaction, a statement borrows a connection for only as long as it takes |
| Every piece of news took three trips. With 240 payments per second, the news was half a minute late | The worker handles up to a hundred messages at once, and a payment wakes it: [record 7](0007-transactional-outbox.md) |
| 300 people signed up within ten seconds. Hashing their passwords occupied all processors, and the payments of everybody else took five seconds | Signing up and signing in get half of the processors |
| Beyond the limit, hardly anybody got an answer | An instance works on 20 requests at once and lets 200 wait. Whoever comes then is told at once to come back in a second |

**Why 20 at once?** Because more do not get more done. This is what happened with 800 payments per second, which is
far too many, for twenty seconds:

| Requests at once | Requests that were answered | Half of them within | 95 % within |
|---|---|---|---|
| 10 | 17,362 | 208 ms | 419 ms |
| 20 | 18,850 | 200 ms | 397 ms |
| 40 | 19,144 | 215 ms | 423 ms |
| 80 | 13,958 | 300 ms | 888 ms |

**The result**, measured on four processor cores that the application, PostgreSQL, Grafana and the load test had to
share. For every payment, somebody also looked at their wallets and somebody else at their statement:

| | Before | After |
|---|---|---|
| The most payments per second before something gives: an error, late news, or 5 % of the payments taking longer than half a second | 180 | 400 |
| 100 payments per second: 95 % of them took | 17 ms | 8 ms |
| … and PostgreSQL needed | 0.95 cores | 0.45 cores |
| 600 payments per second | Everybody waited for more than ten seconds, and one time the process died | 95 % of the answers took 0.25 seconds. One request in five was turned away, at once |
| 300 people signing up within ten seconds, next to 100 payments per second: 95 % of the payments took | 5.2 seconds | 13 ms. 160 of the 300 had to come back later |

## Alternatives

- **k6 and JMeter** are just as well known. Tests for k6 are written in JavaScript, and those for JMeter are XML
  files that need its own editor. With Gatling they are in Java, like the end-to-end tests.
- **More database connections** are the obvious answer when requests wait for one. But the processors were busy, not
  the connections. More of them would only have meant that everybody waits longer, as the first table shows.
- **More instances** are the answer when there are more customers. They do not replace the limit: it takes a while
  until a new instance is there, and until then the others have to survive.

## Consequences

- A mistake in a queued statement shows up a little later than it was made, with the next query or with the commit.
- A prepared statement keeps its plan. One that was made while a table was nearly empty reads that table from start
  to end, and still does so when it has a million rows. On a new database, the first version of this change made
  everything slower. PostgreSQL makes new plans whenever it has counted the rows again, so `compose.yaml` tells it
  to do that more often. A database that has been in use for a while does not grow fast enough for this to matter.
- Clients have to be prepared for the answer 503. The web interface comes back twice by itself, and only then asks
  its users to try again in a moment. No payment is made twice, because of the
  [idempotency key](0006-idempotency-in-the-transaction.md).
- The figures compare two versions on one computer. They are not a promise for any other.
