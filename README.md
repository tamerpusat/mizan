# Mizan

[![CI](https://github.com/tamerpusat/mizan/actions/workflows/ci.yml/badge.svg)](https://github.com/tamerpusat/mizan/actions/workflows/ci.yml) [Türkçe](README.tr.md)

Mizan is a digital wallet that keeps its books the way a bank does. People open wallets in different
currencies, add money at their bank, pay each other and have it paid out again. Every payment is booked twice, once for the
sender and once for the recipient, in a ledger that nobody can change afterwards.

The name is Turkish for *trial balance*: the calculation with which accountants prove that no money is
missing.

![A wallet with its balance, its statement and a payment that is about to be sent](docs/images/wallet-en.png)

It is built with .NET 10, PostgreSQL, RabbitMQ, Dapper, MediatR and FluentValidation. The end-to-end tests are
written in Java, with Selenium, Cucumber, TestNG and Allure.

## Try it

All you need is Docker.

```bash
docker compose up --build
```

Open <http://localhost:8080> in two tabs and create an account in each. Every tab has its own customer, so you
can send money from one to the other. The interface starts in Turkish. The switch to English is at the top.

- Money comes from a test bank, and nobody is charged. On its payment page you can choose what goes wrong: it can decline the
  payment, forget to report it, or speak of money that never comes.
- When you withdraw money, *Use an example* fills in an account at the same bank. If its number ends in `02` instead of `01`,
  the account is closed: `TR18 0099 9000 0000 0000 0000 02`. [The other numbers](src/TestBank/Mizan.TestBank/Habit.cs) make
  the bank lose its answer or repeat itself.
- For the back office, sign in as `operator@mizan.local` with the password `operator-password`. *Ask the bank* compares the
  ledger with the books of the bank at once. Otherwise that happens at night.
- The API is documented at <http://localhost:8080/docs>.

## What could go wrong

| What could go wrong | Why it does not | Proof |
|---|---|---|
| Two payments spend the same money at the same moment | Both wallets are locked from the moment the balance is read until the money has moved | [`ConcurrencyTests`](tests/Mizan.Ledger.IntegrationTests/Api/ConcurrencyTests.cs) |
| Two people pay each other, and both payments wait for each other forever | Wallets are always locked in the same order | [`ConcurrencyTests`](tests/Mizan.Ledger.IntegrationTests/Api/ConcurrencyTests.cs) |
| The connection breaks and the customer pays again | The idempotency key is saved together with the payment, so the second attempt only gets the answer of the first | [`ConcurrencyTests`](tests/Mizan.Ledger.IntegrationTests/Api/ConcurrencyTests.cs), [`payments.feature`](e2e/src/test/resources/features/payments.feature) |
| A bug books only half of a payment | PostgreSQL adds up the entries at every commit, and refuses if the sum is not zero | [`LedgerRulesTests`](tests/Mizan.Ledger.IntegrationTests/Database/LedgerRulesTests.cs) |
| Somebody rewrites history with SQL | Triggers refuse to change or delete anything in the ledger | [`LedgerRulesTests`](tests/Mizan.Ledger.IntegrationTests/Database/LedgerRulesTests.cs) |
| The application crashes before the recipient is told | The news is saved together with the payment, and passed on until it has arrived. Whoever gets it twice notices | [`OutboxTests`](tests/Mizan.BuildingBlocks.Tests/Messaging/OutboxTests.cs), [`InboxTests`](tests/Mizan.BuildingBlocks.Tests/Messaging/InboxTests.cs) |
| A service, its database or the message broker is away | Payments go on, and whatever the others have missed waits for them | [`DeliveryTests`](tests/Mizan.BuildingBlocks.Tests/Messaging/DeliveryTests.cs), [`payments.feature`](e2e/src/test/resources/features/payments.feature) |
| One service changes a message, and another one can no longer read it | Every service writes down what it needs, and the others compare that with what they really send | [`ContractTests`](tests/Mizan.Ledger.IntegrationTests/Api/ContractTests.cs), [`contracts`](contracts) |
| A bank pays money out, and its answer gets lost | Nobody takes that for a no. The bank is asked again under the same reference, until it is certain what has become of the money | [`PayoutTests`](tests/Mizan.Banking.Tests/Payouts/PayoutTests.cs), [`withdrawals.feature`](e2e/src/test/resources/features/withdrawals.feature) |
| Somebody says that they have paid, and has not | What the browser says does not count. Only the bank can say so, and it signs everything that it reports, together with the time | [`WebhookSignatureTests`](tests/Mizan.Banking.Tests/Infrastructure/WebhookSignatureTests.cs), [`ReportTests`](tests/Mizan.Banking.Tests/Payouts/ReportTests.cs) |
| Somebody has paid, and nobody hears of it | The bank is asked about every payment that it has not reported. And however often it says so, the money is booked once | [`TopUpTests`](tests/Mizan.Banking.Tests/TopUps/TopUpTests.cs), [`adding_money.feature`](e2e/src/test/resources/features/adding_money.feature) |
| The money in the ledger is not at the bank: it has never come, it was paid out twice, or somebody has written it into the database | Every night, the books of the bank are compared with the ledger, payment by payment. An operator decides about every difference | [`BankComparisonTests`](tests/Mizan.Ledger.IntegrationTests/Api/BankComparisonTests.cs), [`reconciliation.feature`](e2e/src/test/resources/features/reconciliation.feature) |
| Somebody uses a wallet to hide where stolen money goes | A service looks at every payment for suspicious patterns. If it is urgent, the wallet is frozen at once, and an operator decides | [`FindingCasesTests`](tests/Mizan.Risk.Tests/Cases/FindingCasesTests.cs), [`risk.feature`](e2e/src/test/resources/features/risk.feature) |
| Everybody pays at the same moment, and nobody gets an answer | An instance takes on only what it can finish soon, and asks the others at once to come back in a second | [`OverloadTests`](tests/Mizan.Ledger.IntegrationTests/Api/OverloadTests.cs), [the load test](load/README.md) |

And if something does go wrong one day, it will not go unnoticed. The back office adds up the whole ledger, and compares it
with every balance and with the books of the bank:

![The back office with the trial balance, the books of the bank, a payment that never came, and a suspicious wallet](docs/images/back-office-en.png)

## How it is built

Whoever comes from outside only gets to the gateway. It serves the web interface, and passes everything else on. Every
service has a database of its own. The ledger tells the others what has happened, and does not wait for them.

```mermaid
flowchart LR
    Browser --> Gateway
    Gateway --> Ledger --> ledgerdb[(PostgreSQL)]
    Gateway --> Notifications --> notificationsdb[(PostgreSQL)]
    Gateway --> Risk --> riskdb[(PostgreSQL)]
    Gateway --> Banking --> bankingdb[(PostgreSQL)]
    Ledger -. "what has happened" .-> RabbitMQ
    RabbitMQ -.-> Notifications & Risk & Banking
    Risk -. "freeze this wallet" .-> RabbitMQ
    Banking -. "this money has arrived" .-> RabbitMQ
    RabbitMQ -.-> Ledger
    Banking <--> Bank[A bank]
```

| Folder | What is in it |
|---|---|
| [`Gateway`](src/Gateway) | The web interface in plain JavaScript, and the way to the services |
| [`Ledger`](src/Ledger) | The service that keeps the books: customers, wallets and payments |
| [`Notifications`](src/Notifications) | The service that tells customers what has happened to their money |
| [`Risk`](src/Risk) | The service that looks for suspicious wallets |
| [`Banking`](src/Banking) | The service that talks to the bank: about money that comes, about money that goes, and every night about what the bank has booked |
| [`TestBank`](src/TestBank) | A bank for development and tests, which can also lose answers, repeat itself and refuse. It is no part of the product |
| [`BuildingBlocks`](src/BuildingBlocks) | What every service needs and nobody should write twice: the pipeline around the use cases, transactions, migrations, messages, tokens, measurements |

The ledger consists of layers, each in a project of its own. An arrow means "depends on". The rules about money are at
the end of all arrows, and know nothing about databases or HTTP.

```mermaid
flowchart LR
    Api --> Infrastructure --> Application
    Api --> Persistence --> Application
    Application --> Domain
```

| Project | What is in it |
|---|---|
| [`Domain`](src/Ledger/Mizan.Ledger.Domain) | The rules: when a transfer is allowed, and which entries it writes |
| [`Application`](src/Ledger/Mizan.Ledger.Application) | A folder for every use case, with its command or query, its validator and its handler |
| [`Persistence`](src/Ledger/Mizan.Ledger.Persistence) | The data access layer: repositories, migrations, and a `.sql` file for every statement |
| [`Infrastructure`](src/Ledger/Mizan.Ledger.Infrastructure) | The key for the tokens, password hashing and the way to the broker |
| [`Api`](src/Ledger/Mizan.Ledger.Api) | The endpoints |

Every use case runs through the same MediatR pipeline:

```mermaid
flowchart LR
    Telemetry --> Logging --> Validation --> Transaction --> Idempotency --> Handler
```

So a handler contains its use case and nothing else. A good place to start reading is
[`TransferMoneyHandler`](src/Ledger/Mizan.Ledger.Application/Payments/TransferMoney/TransferMoneyHandler.cs).

Why it is built like this, what the alternatives were and what it costs is written down in
[nineteen short records](docs/adr/README.md).

## What it is doing right now

```bash
docker compose --profile monitoring up --build
```

This also starts Grafana on <http://localhost:3000>. The dashboard shows how long payments take, how many are
refused and why, and how late the news about them arrives. Every dot in *How long a payment takes* is a payment,
and leads to its trace: statement by statement and from service to service, up to the news for its recipient.

![The trace of a payment that was answered after 4 ms. The news about it and the search for suspicious wallets are done after 10 ms](docs/images/trace.png)

Thirteen alerts watch over it, each with a chapter in the [runbook](docs/runbook.md) that says what to do. The measuring
is done with OpenTelemetry, so any other product can take the place of Grafana.

## How much it can take

[The load test](load/README.md) lets hundreds of customers pay each other at once, and then checks every balance.
The first version did not survive it. [Record 12](docs/adr/0012-load-test.md) tells what was wrong with it, and
what has changed since:

| | The first version | Now |
|---|---|---|
| Payments per second before something gives | 180 | 300 |
| 95 % of the payments are done within, at 100 per second | 19 ms | 9 ms |
| 600 payments per second | Everybody waits for more than ten seconds | 95 % of the payments are done within 0.7 seconds. Whoever is too much is asked at once to come back in a second |
| 300 people sign up within ten seconds | Everybody else's payments take five seconds | Everybody else's payments take 12 ms |

Four processor cores did all the work: every service with its database, the broker, Grafana, and the load test itself.
The first version was a single application. Now there are five, and one of them looks for suspicious wallets. The record
also says what that costs. This is what the dashboard looks like while the load goes up, until some requests are turned
away:

![The dashboard while the load goes up. In the last minute there were 217 payments per second, and 95 % of them took less than 72 ms. Some requests are turned away now, and the news begins to wait](docs/images/dashboard.png)

## Tests

| Tests | How many | They need |
|---|---|---|
| Unit tests | 209 | nothing |
| Architecture tests, which keep services and layers apart | 39 | nothing |
| Tests of the gateway | 19 | nothing |
| Integration tests with a real PostgreSQL and a real RabbitMQ | 245 | Docker |
| End-to-end scenarios, in Chrome and Firefox, in Turkish and English | 74 | Docker and Java 21 |

With the .NET 10 SDK, this runs the first four:

```bash
dotnet test
```

[The end-to-end tests](e2e/README.md) also compare screens with approved pictures, check their accessibility, and
cut the connection in the middle of a payment. Four more scenarios make sure that the dashboard and the alerts look for
something that is really measured. GitHub Actions runs everything on every push, and a small version of the load
test as well.

## Working on it

The databases and the broker can stay in containers while the services run in your editor, where you can stop them at any
line:

```bash
docker compose up --wait ledger-db notifications-db risk-db banking-db test-bank-db broker
```

Then start `Mizan.Ledger.Api`, `Mizan.Notifications`, `Mizan.Risk`, `Mizan.Banking`, `Mizan.TestBank` and
`Mizan.Gateway`, each with F5 or with `dotnet run`. The application is on <http://localhost:8080> again.

## What is missing

- Idempotency keys are never deleted. A nightly job should remove the old ones.
- The access token is kept in the browser tab for an hour. An `HttpOnly` cookie would be out of reach for
  injected scripts. Until then, a strict content security policy keeps such scripts from running.

## Licence

[MIT](LICENSE)
