# Load test

How many payments per second can Mizan take, and what happens when there are more? The test is written in Java,
with [Gatling](https://gatling.io).

## Running it

You need Docker and Java 21.

```bash
docker compose --profile monitoring up --build --detach
```

```bash
cd load
./mvnw gatling:test
```

The first command starts the application together with Grafana, the second one sends a hundred payments per
second for a minute. In the meantime, the dashboard on <http://localhost:3000> shows what is going on inside. At
the end, there is a report in `target/gatling`.

| Option | What it does |
|---|---|
| `-Dpayments=300` | sends 300 payments per second |
| `-Dseconds=120` | goes on for two minutes |
| `-Dload=climbing` | goes up to that number of payments in ten steps, to see where it ends |
| `-Dcustomers=500` | has 500 customers instead of 200. The fewer there are, the more often two payments need the same wallet |
| `-Dpatience=10` | gives the news ten seconds to catch up, instead of five |
| `-Dapp.url=https://…` | tests an application that runs somewhere else |

## What it does

1. It waits until the application is ready.
2. The customers open their accounts, only a few at a time, and pay money into their wallets at the test bank.
3. They pay each other. Just as many look at their wallets and their statements in the meantime. One payment in
   twenty is sent twice, with the same idempotency key. Whoever is turned away comes back after a second.
4. One last payment is made. Its recipient has to hear about it soon, or else the news has fallen behind.
5. All balances are compared with what the test has counted itself, and the trial balance has to balance.

New payments come whether or not the earlier ones are done. That is how customers behave: they do not know that
others are still waiting. A test that waits for an answer before it sends the next request becomes slow together
with the application, and never sees it collapse.

## When it is red

- A request failed.
- One payment in twenty took longer than half a second.
- The news did not catch up.
- A balance is wrong, even if it is only one.

With `-Dload=climbing`, red is to be expected, because the test goes on until something gives. But the balances
have to be right even then.

GitHub Actions runs a small version on every push. That one is not about speed, because no two of those machines
are alike. It makes sure that the books are right when many people pay at once.

What the test has found so far is in [record 12](../docs/adr/0012-load-test.md).
