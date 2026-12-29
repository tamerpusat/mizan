# 18. Let customers pay on the page of the bank, and believe only the bank

## Context

At first, money came into a wallet with a click. In real life it comes from a bank. Whether it has arrived is something
that neither the customer nor their browser can be asked: both could say so without having paid.

## Decision

**The customer pays on the page of the bank, and the money is in the wallet when the bank says that it has arrived.**

```mermaid
sequenceDiagram
    actor Customer
    participant Banking
    participant Bank
    participant Ledger
    Customer->>Banking: I want to add 250 TRY
    Banking-->>Customer: a signed link
    Customer->>Bank: opens the link, and pays
    Bank->>Banking: this has been paid (signed)
    Banking->>Ledger: book it
    Bank-->>Customer: back to Mizan
    Customer->>Banking: has it arrived?
    Banking-->>Customer: yes
```

- **The link says everything that the bank has to know, and is signed.** So nobody can change the amount, and the bank need
  not be asked before. Whoever does not pay within half an hour has to start again.
- **What the browser says does not count.** That a customer comes back from the bank proves nothing. The page asks the
  server, and the server waits for the bank.
- **A report that gets lost is fetched.** The bank is asked about every payment that it has not reported: after one minute,
  after two, four, eight, and so on, until nobody can pay any more.
- **Money that has arrived is always booked.** Also if the wallet has been frozen in the meantime, or if nobody expected it
  any more. And it is booked once: the deposit in the ledger has the same id as the payment at the bank.
- **An operator can only reverse transfers between customers.** Until now, a deposit could be reversed too. But the money
  is at the bank, and stays there whatever the ledger says. It has to leave the same way that it came: as a withdrawal. The
  only exception is money that the bank turns out [not to have](0019-the-books-of-the-bank.md).
- **The service for the banks knows the wallets itself.** It hears from the ledger whom a wallet belongs to and whether it is
  frozen, and only the latest news counts, in whatever order they arrive. A migration of the ledger tells it about the
  wallets that were there before.

`Money` and `Currency` have moved into the [shared kernel](../../src/BuildingBlocks/Mizan.SharedKernel), because now there
are two services that calculate with them.

## Alternatives

- **Asking the bank for a payment page first**, as many payment providers want it. The link is shorter then. But the
  customer waits for one more answer, and without the bank they cannot even begin.
- **A form for the card on our own page** keeps the customer here. It also means to handle card numbers, with all the rules
  that apply to whoever does that.
- **Asking the ledger every time whom a wallet belongs to** is always up to date. But then nobody could pay while the ledger
  is away, and the two would have to know each other's addresses.

## Consequences

- For some milliseconds, a new wallet is unknown to the service for the banks. No customer is that fast, but tests are, and
  have to try again.
- Every test that needs money has to pay for it at the bank, from the scenarios in the browser to the load test. It takes
  about a tenth of a second.
- In development, the gateway also leads to the payment page of the [test bank](../../src/TestBank). So one address is enough,
  for a browser on the same computer as well as for one in a container. The page looks like nothing else here, and says that
  it is not a real bank.
