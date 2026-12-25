# 16. Look for suspicious wallets right after the payment, and let people decide

## Context

Stolen money rarely stays where it arrives. It goes through the wallets of people who are paid for that, and an hour
later nobody can get it back. A payment company is expected to notice. But the same pattern can also be somebody who
lends their brother the money for a car.

## Decision

**A service of its own looks at every payment, right after it was made.** It hears about it from the ledger, and
remembers for every wallet what went in and out in the last 24 hours. Money that goes to a bank is as gone as money that
goes to another customer. Three rules look at that:

| Pattern | What it looks like | What happens |
|---|---|---|
| Passing through | A lot of money arrives, and at least 90 % of it is gone again within an hour | The wallet is frozen at once. The money would be gone by the time that somebody has looked at it |
| Many senders | Ten people or more pay a lot of money together | An operator looks at it |
| Splitting | Three payments or more, all of them a little below what counts as a lot | An operator looks at it |

What counts as a lot in which currency stands in the settings, together with all the other limits.

- **A person has the last word.** They say whether the suspicion is right, and the wallet stays frozen or can be used
  again. What they have looked at does not count a second time.
- **The ledger remains the master of its wallets.** The risk service cannot freeze any of them, it can only ask for it.
  An event such as `ledger.events.money-transferred.v1` tells whoever wants to know what has happened. A command such as
  `ledger.commands.freeze-wallet.v1` goes to the one who can do it, and the broker accepts it only from the risk service.
- **A case can only undo what it has done itself.** The ledger remembers for which case it has frozen a wallet. What an
  operator has frozen stays frozen, whatever becomes of the case.
- **The order of the messages does not matter.** All wallets that are involved are looked at again after every payment, as of the time of
  their last one. And when a request to freeze a wallet arrives after the one that takes it back, the ledger sees that it
  is older, and ignores it.
- **Two payments at the same moment do not miss each other.** Whoever deals with a payment first locks both wallets.
  Otherwise two instances might each see one half of a pattern. An operator's decision waits for the same lock.

## Alternatives

- **Asking before the payment** would stop the one that completes the pattern as well. But then every payment would have
  to wait for one more service, and without it nobody could pay.
- **Rules inside of the ledger** would see everything at once. But rules like these change all the time, and a mistake in
  them must not be able to stop a payment.
- **Machine learning** finds patterns that nobody has thought of. It needs many decided cases to learn from, and this is
  where they come from.
- **An engine for rules** lets people change them who do not write code. Three rules with a few lines each are easier to
  read and to test than a language of their own.

## Consequences

- The payment that completes the pattern still goes through, because the wallet is frozen a moment later. The back
  office can take it back.
- Now and then, the wallet of an honest customer is frozen. They are told at once, and their case is at the top of the
  list.
- While the service is away, nobody looks. When it is back, it looks at everything that it has missed, as if it had
  heard about it in time.
