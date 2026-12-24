Feature: Payments
  Money arrives within moments, and never twice.

  Background:
    Given Ayşe has a wallet with 1,000.00 TRY
    And Barış has a TRY wallet

  Rule: Both sides see the same payment

    @smoke
    Scenario: The recipient does not have to do anything
      Given Barış is looking at the site
      When Ayşe sends 250.75 TRY to Barış for "Dinner"
      Then Ayşe is told "250.75 TRY sent."
      And Ayşe has 749.25 TRY
      And the statement of Ayşe starts with
        | To Barış    | Dinner | -250.75   |
        | Money added |        | +1,000.00 |
      And Barış is notified "You received 250.75 TRY from Ayşe."
      And Barış has 250.75 TRY
      And the statement of Barış starts with
        | From Ayşe | Dinner | +250.75 |

  Rule: A payment that is not allowed moves no money

    Scenario: More than there is
      When Ayşe sends 1,000.01 TRY to Barış for "Too much"
      Then Ayşe is told "There is not enough money in the wallet."
      And Ayşe has 1,000.00 TRY

    Scenario: More than the limit for 24 hours
      Given Ayşe has added 60,000.00 TRY
      And Ayşe has sent 49,999.99 TRY to Barış for "Car"
      When Ayşe sends 0.02 TRY to Barış for "One cent too many"
      Then Ayşe is told "This would exceed what you can send within 24 hours."
      And Ayşe has 11,000.01 TRY

    Scenario: A typing mistake in the wallet number
      When Ayşe sends 10.00 TRY to the wallet number "MZ00 1234 5678 9012"
      Then Ayşe is told "This is not a valid wallet number. Check it for typing mistakes." about "To wallet number"
      And Ayşe has 1,000.00 TRY

    Scenario: A wallet in another currency
      When Ayşe sends 10.00 TRY to the EUR wallet of Barış
      Then Ayşe is told "The recipient's wallet is in a different currency."
      And Ayşe has 1,000.00 TRY

    Scenario: A frozen wallet
      Given the TRY wallet of Ayşe is frozen
      When Ayşe sends 10.00 TRY to Barış for "Dinner"
      Then Ayşe is told "This wallet is frozen. It can neither send nor receive money until our team unlocks it."
      And Ayşe is told "The wallet is frozen. Contact support to use it again."
      And Ayşe has 1,000.00 TRY

  Rule: Nobody pays twice

    Scenario: An impatient double click
      When Ayşe sends 100.00 TRY to Barış for "Dinner" with a double click
      Then Ayşe is told "100.00 TRY sent."
      And Barış has 100.00 TRY
      And Ayşe has 900.00 TRY

    Scenario: A click too many, after the payment has gone through
      Given Ayşe sends 100.00 TRY to Barış for "Dinner"
      And Ayşe is told "100.00 TRY sent."
      When Ayşe impatiently clicks once more
      Then Ayşe is told "100.00 TRY sent."
      And Barış has 100.00 TRY
      And Ayşe has 900.00 TRY

    @smoke
    Scenario: The connection breaks before the answer arrives
      Given the answer to the next payment of Ayşe gets lost
      When Ayşe sends 100.00 TRY to Barış for "Dinner"
      Then Ayşe is told "The connection was lost, so this payment is not confirmed yet. Send it again unchanged: it will not be paid twice."
      But Barış has 100.00 TRY
      When Ayşe sends the same payment again
      Then Ayşe is told "100.00 TRY sent."
      And Ayşe has 900.00 TRY
      And Barış has 100.00 TRY

  Rule: Payments go on, whatever else is out of order

    Scenario: The notifications are away for a while
      Given the notifications of Barış cannot be reached
      When Ayşe sends 100.00 TRY to Barış for "Dinner"
      Then Ayşe is told "100.00 TRY sent."
      And Barış has 100.00 TRY
      And Barış is told "Notifications cannot be shown right now. Your payments are not affected."
      When the notifications of Barış can be reached again
      Then Barış is notified "You received 100.00 TRY from Ayşe."
      And Barış is no longer told "Notifications cannot be shown right now. Your payments are not affected."

  Rule: A crowd delays a payment, but does not stop it

    Scenario: Too much is going on for a moment
      Given the server is too busy for the next 2 attempts of Ayşe to pay
      When Ayşe sends 100.00 TRY to Barış for "Dinner"
      Then Ayşe is told "100.00 TRY sent."
      And Ayşe has 900.00 TRY
      And Barış has 100.00 TRY

    Scenario: Too much is going on for longer than that
      Given the server is too busy for the next 3 attempts of Ayşe to pay
      When Ayşe sends 100.00 TRY to Barış for "Dinner"
      Then Ayşe is told "A lot is going on here right now. Please try again in a moment."
      And Ayşe has 1,000.00 TRY
      When Ayşe sends the same payment again
      Then Ayşe is told "100.00 TRY sent."
      And Ayşe has 900.00 TRY
      And Barış has 100.00 TRY
