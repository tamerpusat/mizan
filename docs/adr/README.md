# Decisions

Each record says what was decided, why, what else was possible, and what it costs.

| | Decision |
|---|---|
| [0001](0001-layers.md) | Layers, with the data access layer in a project of its own |
| [0002](0002-mediatr-12.md) | Stay on MediatR 12, the last free version |
| [0003](0003-dapper-and-sql-files.md) | Dapper, with every statement in a `.sql` file |
| [0004](0004-append-only-ledger.md) | An append-only ledger, guarded by the database itself |
| [0005](0005-locks-in-a-fixed-order.md) | Lock wallets before reading them, in a fixed order |
| [0006](0006-idempotency-in-the-transaction.md) | Save the idempotency key in the transaction of the payment |
| [0007](0007-transactional-outbox.md) | Tell the rest of the system through a transactional outbox |
| [0008](0008-results-and-exceptions.md) | Results for refusals, exceptions for accidents |
| [0009](0009-codes-and-texts.md) | The server sends codes, the browser speaks the language |
| [0010](0010-end-to-end-tests.md) | How the end-to-end tests are built |
| [0011](0011-telemetry.md) | Measure with OpenTelemetry, and test what is measured |
| [0012](0012-load-test.md) | Look for the limit with a load test, and turn away what is beyond it |
| [0013](0013-gateway-and-tokens.md) | One door to the outside, and tokens that every service checks itself |
| [0014](0014-services-and-messages.md) | Services tell each other what has happened |
| [0015](0015-contract-tests.md) | Services write down what they need from each other, as tests |
| [0016](0016-suspicious-wallets.md) | Look for suspicious wallets right after the payment, and let people decide |
| [0017](0017-money-for-a-bank.md) | Write down what a bank has to pay, and ask until it is certain |
| [0018](0018-paying-at-the-bank.md) | Let customers pay on the page of the bank, and believe only the bank |
| [0019](0019-the-books-of-the-bank.md) | Compare the ledger with the books of the bank every night |
