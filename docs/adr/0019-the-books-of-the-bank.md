# 19. Compare the ledger with the books of the bank every night

## Context

The trial balance shows that the ledger agrees with itself. It can do that and still be wrong. The bank may have forgotten
to say something, paid twice, or taken money back that had already come. And whoever can write into the database can book
money for themselves, properly, with both entries and the right balance.

## Decision

**Every night, the statement of the bank is compared with the ledger, payment by payment.**

```mermaid
sequenceDiagram
    participant Bank
    participant Banking
    participant Ledger
    actor Operator
    Banking->>Bank: what have you booked yesterday?
    Bank-->>Banking: a statement
    Note over Banking: whatever the bank has<br/>forgotten to report is booked
    Banking->>Ledger: this is what the bank says
    Operator->>Ledger: where do you two differ?
    Operator->>Ledger: take this back, and that has a reason
```

- **The statement comes as camt.053**, the form of ISO 20022 that banks use for this. The service for the banks reads it and
  passes on what the ledger needs, so the ledger knows nothing about banks and their files. If the lines do not add up to the
  balance, the whole statement is refused: a line that is missing would look like money that is missing.
- **One day comes after the other.** A day is finished when the bank has said everything about it, and only then the next one
  begins. So nights that were missed are made up for. Whoever does not want to wait for the night can ask at any time.
- **Nothing is missing before everything has arrived.** Messages can overtake each other, and one of them can get stuck. The
  payments on it would seem to be missing, and somebody could take them back from the customers. So every message says how many
  lines there are on the account in all, from the first day on, and nobody misses anything as long as the ledger has fewer.
- **A difference is not stored, but calculated.** A view puts both sides next to each other. When a payment that was missing
  is booked, the difference is gone, and nobody has to clean up.
- **Whatever has the same reference counts together.** So it shows if the bank pays twice, or takes money back.
- **After every statement, the books are closed**, as accountants do it: what the two agree on is not looked at again, and only
  the payments about which they differ are carried forward. If something new happens to a closed payment, all of it counts
  again. What is closed is known by the number of an entry and not by its time, because whoever forges an entry can choose its
  time.
- **An operator decides.** A deposit that the bank does not have can be taken back. This is the only way to undo a deposit,
  because it is the only place where somebody has proven that the money is not there. Everything else gets an explanation. It
  stays next to the difference, and only counts as long as the amounts are the same.

## Alternatives

- **Comparing only the balances** is quick. But it does not say where to look, and two mistakes can cancel each other out.
- **Comparing in the service for the banks** would keep the ledger smaller. That service only knows what the ledger has told
  it. A payment that nobody was told about, because somebody has written it into the database, is just what this has to find.
- **Storing every difference as a case**, like the suspicious wallets, would show how long somebody took to solve it. But then
  a case could still be open although the money has arrived.

## Consequences

- The first version compared everything, every time. With a million payments that took four seconds, once a minute for the
  alert and whenever somebody looked at the page, and it would have taken longer every day. Since the books are closed, it
  takes half a second, however many payments there have been.
- A long statement travels in parts of 5,000 lines, because the broker refuses messages of more than 16 MB, and everything
  behind such a message would have to wait. A statement with 60,000 lines is in the ledger after seven seconds, and whoever
  adds money in the meantime has it in less than one.
- If the bank takes a line back that it has booked before, the ledger has more of them than it should. Then the comparison stops,
  there is an alert, and somebody has to ask the bank.
- What was booked before the comparison existed is not compared.
- The test bank keeps its books in a database now. Otherwise it would forget them when it is started again, and the ledger
  would miss all that money.
