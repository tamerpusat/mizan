Feature: Reconciliation
  The trial balance shows that the ledger agrees with itself. But is the money really there? Only the books of the bank can
  say so. They come every night, and whenever the operator asks for them.

  Background:
    Given Ayşe has a TRY wallet

  Rule: What the bank has never said is found in its books

    Scenario: The bank has got the money, and says so to nobody
      Given the bank of Ayşe never says that it has got the money
      And Ayşe adds "250" to the TRY wallet
      And Ayşe pays at the bank
      And Ayşe is told "Waiting for the bank to confirm your payment…"
      When the operator asks the bank for its books
      Then Ayşe is told after a while "250.00 TRY added."
      And Ayşe has 250.00 TRY

  Rule: Where the two do not agree, somebody has to decide

    @smoke
    Scenario: The bank does not have the money that it has spoken of
      Given the bank of Ayşe says that it has got money that never comes
      And Ayşe has added 250.00 TRY
      When the operator asks the bank for its books
      Then the operator sees what is different about the TRY wallet of Ayşe: "The bank does not have this money."
      When the operator takes the money back from the TRY wallet of Ayşe because "It has never come"
      Then the operator sees no difference about the TRY wallet of Ayşe
      And Ayşe has 0.00 TRY
      And Ayşe is notified "Your bank has not passed on your payment of 250.00 TRY, so it was taken out of your wallet again."
      And the statement of Ayşe starts with
        | Reversed by our team | It has never come | -250.00 |
        | Money added          |                   | +250.00 |

    Scenario: The bank has paid twice
      Given Ayşe has added 1,000.00 TRY
      And the bank of Ayşe pays twice
      And Ayşe has withdrawn 250.00 TRY
      And Ayşe is notified after a while "250.00 TRY has arrived in your bank account."
      When the operator asks the bank for its books
      Then the operator sees what is different about the TRY wallet of Ayşe: "The bank has booked another amount."
      When the operator explains the difference about the TRY wallet of Ayşe with "The bank gives it back tomorrow"
      Then the operator sees the explanation "The bank gives it back tomorrow" about the TRY wallet of Ayşe
