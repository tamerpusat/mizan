# 15. Services write down what they need from each other, as tests

## Context

Somebody gives a field in a message of the ledger a better name. It compiles, and all tests of the ledger pass. From
then on, customers are told that they have received money from nobody. No compiler sees across the border between two
services, and that is the price of being able to deploy them one by one.

## Decision

**The receiver writes down what it needs, and the sender proves that it delivers it.** Both do so in their ordinary
tests, with [Pact](https://pact.io):

1. A test of the notifications says: "When a transfer has been made, I need the amount, the currency, the name of the
   sender and the id of the recipient." It then sends an example that has just that in it, and nothing else, all the way
   from the broker to the customer. If the service needed anything it has not mentioned, the test would fail.
2. What it needs is written into [`contracts/`](../../contracts).
3. A test of the ledger makes a transfer, takes the real message from the broker, and compares it with the contract.

- **Only what somebody needs is in a contract.** Everything else in its messages the ledger may change as it likes.
- **A change that somebody could not live with** gets a new name: `money-transferred.v2`. The ledger sends both, until
  nobody listens to the old one.
- **The contracts cannot be out of date.** GitHub Actions deletes them, lets the tests write them again, and checks that
  they are the same.

## Alternatives

- **A shared library** with the classes of all messages lets the compiler do the work. But it only sees that both sides
  fit together when both are built. Whether the version that is running can read the message, it does not know.
- **A schema**, such as JSON Schema or AsyncAPI, says what the sender sends. It does not say what anybody needs, so
  nobody dares to remove anything.
- **End-to-end tests** find such a mistake as well, but later, and they only say that something is missing on a screen.
  They are still there, for everything that a contract cannot know.

## Consequences

- A new message needs two tests, one on each side.
- Sender and receiver live in one repository, so one folder is enough. With several repositories, a
  [Pact Broker](https://docs.pact.io/pact_broker) would take its place, and would also know which versions are running.
- The library would report every use of it to its makers. [`Contract`](../../tests/Mizan.Testing/Contract.cs) switches
  that off.
