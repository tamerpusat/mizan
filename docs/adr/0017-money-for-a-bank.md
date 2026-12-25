# 17. Write down what a bank has to pay, and ask until it is certain

## Context

When a customer has money paid out, two systems have to agree that do not share a transaction: the ledger and a bank. The
bank takes its time. It can be out of order, its answer can get lost, and what it reports can come twice or never. Whoever
gives the money back too early pays it twice, and whoever forgets about it has lost it.

## Decision

**The money leaves the wallet before the bank knows anything about it.** It moves to an account of its own, for everything
that is on its way. So nobody can spend it a second time, and the books balance at every moment: the trial balance says how
much the banks still have to pay out. Later it either moves on to the bank or back to the wallet.

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Waiting: withdrawal
    Waiting --> Waiting: no answer
    Waiting --> Accepted: the bank has the order
    Accepted --> Accepted: no news
    Waiting --> Completed
    Accepted --> Completed: the bank has paid
    Waiting --> Rejected
    Accepted --> Rejected: the bank cannot pay
    Completed --> [*]
    Rejected --> [*]: the money goes back
```

- **No answer is not a no.** Perhaps the bank has got the order and paid. All that helps is to ask again, under the same
  reference: the bank pays every reference once, and answers with what has become of it. The pauses grow up to five
  minutes, and nobody ever gives up. After half an hour, somebody [is told](../runbook.md#moneyisstuck).
- **A service of its own talks to the bank.** The ledger tells it about the withdrawal, and it writes the order down. Then it
  asks the bank outside of any transaction, so that nobody has to wait for a lock while the bank is thinking. Several
  instances share the work: each payout is reserved for a minute. If an instance dies, another one asks again.
- **The bank reports the outcome, and is asked if it does not.** What it reports is a message like all others: stored before
  it is answered, recognised if it comes twice, and tried again if something goes wrong.
- **Only the bank can report something.** The address is open to the whole internet, so the bank signs every report together
  with the time (HMAC-SHA256). After five minutes, the signature is worth nothing.
- **Nothing happens twice in the ledger.** A withdrawal is either paid out or returned, and only once. A constraint in the
  database guards that, whatever the services do.
- **The ledger only obeys the one who knows.** At the broker, the service for the banks can only report on withdrawals, and
  the one for risks can only freeze wallets. An operator can reverse nothing that has to do with a bank.

**A test bank stands in for the real one.** It is a program of its own that shares no code with the others. The last four
digits of an account decide what it does: pay, refuse, lose its answer, forget to report, or report everything twice. So
every scenario gets the bank that it needs, and all of them can run at the same time. The other direction, from the bank
into a wallet, is in [record 18](0018-paying-at-the-bank.md).

## Alternatives

- **Asking the bank inside of the transaction** looks simpler. But the wallet would stay locked for as long as the bank
  takes. And if the commit fails after the bank has paid, nobody knows about it.
- **Taking the money out of the wallet when the bank has paid** needs a reservation, or the customer spends it in the
  meantime. The account for money that is on its way is this reservation, and it is visible in the books.
- **Giving up after some attempts** only means that a person has to ask the bank instead.
- **A workflow engine** such as Temporal is worth it when there are many steps. Here it would replace one table with five
  states.

## Consequences

- A withdrawal takes a few seconds instead of a few milliseconds. The customer is told when it has arrived, or why it has
  not.
- If the bank contradicts itself, such as by first having paid and then not, nobody here can know the truth. The message
  is set aside, and a person has to ask.
- The number of the account is in the messages and in the database of the service for the banks, because they need it. The
  ledger keeps only as much of it as the customer needs to recognise it.
