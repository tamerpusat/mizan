# 12. Look for the limit with a load test, and turn away what is beyond it

## Context

Nobody knew how many payments per second the application can take, or what happens after that. The first load test
told. With 200 payments per second, the news about them fell behind. With 280, the payments became slow. After that,
requests piled up until everybody waited for more than ten seconds. In one of two runs, the process then had no
file descriptors left for all the connections, and died.

## Decision

**The load test is part of the project.** [`load/`](../../load/README.md) lets hundreds of customers pay each other,
and checks every balance when they are done. It is written in Java, with Gatling.

**What it found first has been changed**, one thing after the other, with a measurement after each:

| What the test showed | What is different now |
|---|---|
| A payment went to the database eleven times, eight of them while others waited for its locks | A statement whose result nobody waits for goes into a queue. The whole queue travels with the next query or with the commit. Of the eleven trips six are left, three of them with locks |
| PostgreSQL needed more time to plan the statements than to carry them out | They are prepared: every connection plans them once |
| A request kept its connection until it was finished, even while a password was hashed | Outside of a transaction, a statement borrows a connection for only as long as it takes |
| Every piece of news took three trips. With 240 payments per second, the news was half a minute late | The worker handles up to a hundred messages at once, and a payment wakes it: [record 7](0007-transactional-outbox.md) |
| 300 people signed up within ten seconds. Hashing their passwords occupied all processors, and the payments of everybody else took five seconds | Signing up and signing in get half of the processors |
| Beyond the limit, hardly anybody got an answer | An instance works on 20 requests at once and lets some more wait. Whoever comes then is told at once to come back in a second |

**Why 20 at once?** Because more do not get more done. This is what happened with 800 payments per second, which is
far too many, for twenty seconds:

| Requests at once | Requests that were answered | Half of them within | 95 % within |
|---|---|---|---|
| 10 | 17,362 | 208 ms | 419 ms |
| 20 | 18,850 | 200 ms | 397 ms |
| 40 | 19,144 | 215 ms | 423 ms |
| 80 | 13,958 | 300 ms | 888 ms |

**What it found later.** Then the application became [several services](0014-services-and-messages.md) behind
[a gateway](0013-gateway-and-tokens.md). The load test still ran on every push, but only with a few payments. The next
time that somebody sent 300 per second, it was red. Every one of the new processes needs time of its own, and they all
have to share the same processors. A profile showed what else needed time without being of any use:

| What the profile showed | What is different now |
|---|---|
| PostgreSQL still planned some statements every time, in the hope of a better plan for the very values | It is told to plan every statement once |
| Whenever a connection was used again, PostgreSQL first undid settings that nobody had changed | Nothing is undone, because nobody changes any |
| The small image of PostgreSQL, with Alpine, needed a fifth of its time to manage memory | The usual image, with another C library |
| The health checks of three containers started a new process every second, and needed more time than the notifications | They ask every second until the answer is yes, and then twice a minute |
| Every request that only reads something left a line in the log and a whole trace | The measurements count all of them, and one in ten leaves a trace |
| The news competed with the payments for the processors | Payments go first. In `compose.yaml`, everything that can wait gets a quarter of the time of the others when time is short |
| When the computer paused for a fifth of a second, 200 requests were waiting, and the next ones were turned away | 500 can wait. That takes them about half a second, and to come back later would take longer |
| In its first seconds, the load test itself took more than a whole processor away from the application, to compile itself | It begins more slowly, and compiles itself less thoroughly |

**What several services cost** is processor time, because every payment goes through more of them. This is how much a
payment needs, together with the two requests that come with it, when there are 200 per second:

| | One application | With a gateway | With a service for the notifications | Now, with another one that looks for suspicious wallets |
|---|---|---|---|---|
| Gateway and services | 4.1 ms | 5.7 ms | 5.6 ms | 7.1 ms |
| Their databases | 5.1 ms | 5.1 ms | 5.5 ms | 4.1 ms |
| The broker | | | 0.8 ms | 1.2 ms |
| Grafana | 1.2 ms | 1.4 ms | 1.5 ms | 1.2 ms |
| Together | 10.4 ms | 12.2 ms | 13.4 ms | 13.6 ms |

The last service came almost for free, because the changes in the table above had saved so much. In return for the rest,
one of them can be out of order without the others, and each can get as much time as it is worth. Since then, another one
has come that [talks to a bank](0017-money-for-a-bank.md). It has nothing to do with these payments, and only looks every
second whether there is something to do. For that it needs two hundredths of a processor.

**The result**, measured on four processor cores that all services, their databases, the broker, Grafana and the load test
had to share. For every payment, somebody also looked at their wallets and somebody else at their statement. The first
version was a single application, and did not look for suspicious wallets:

| | The first version | Now |
|---|---|---|
| Payments per second before something gives: an error, late news, or 5 % of the payments taking longer than half a second | 180, in every other attempt | 300 in every attempt, and 350 in every other |
| 100 payments per second: 95 % of them took | 19 ms | 9 ms |
| … and PostgreSQL needed | 1.05 cores | 0.47 cores, all three databases together |
| 600 payments per second | Everybody waited for more than ten seconds, and one time the process died | 95 % of the payments were done within 0.7 seconds. One request in four was turned away, at once |
| 300 people signing up within ten seconds, next to 100 payments per second: 95 % of the payments took | 5.2 seconds | 12 ms. 154 of the 300 had to come back later |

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
