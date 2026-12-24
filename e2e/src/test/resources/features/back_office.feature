Feature: Back office
  The operator can prove that the books balance, and puts mistakes right without erasing them.

  Background:
    Given Ayşe has a wallet with 500.00 TRY
    And Barış has a TRY wallet
    And Ayşe has sent 120.00 TRY to Barış for "Concert"

  @smoke
  Scenario: Everything that has been paid adds up
    Then the operator sees the stamp "Balanced"

  Scenario: Finding the payments of a customer
    When the operator looks up the TRY wallet of Barış
    Then the operator only sees the payment "Concert"

  Scenario: A customer without payments
    Given Barış has a EUR wallet
    When the operator looks up the EUR wallet of Barış
    Then the operator sees the hint "No transactions yet."
    And the operator sees no payments

  Scenario: Looking for a wallet that does not exist
    When the operator looks up the wallet number "MZ00 1234 5678 9012"
    Then the operator is told "This is not a valid wallet number. Check it for typing mistakes." about "Find by wallet number"

  @smoke
  Scenario: Taking back a payment that was made by mistake
    Given the operator looks up the TRY wallet of Barış
    When the operator reverses the payment "Concert" because "It was paid twice"
    Then the operator sees that the payment "Concert" is reversed
    And the operator sees the stamp "Balanced"
    And Ayşe has 500.00 TRY
    And Ayşe is notified "A transaction was reversed: 120.00 TRY was returned to your wallet."
    And the statement of Ayşe starts with
      | Reversed by our team | It was paid twice | +120.00 |
      | To Barış             | Concert           | -120.00 |
      | Money added          |                   | +500.00 |

  Scenario: A reversal needs a reason
    Given the operator looks up the TRY wallet of Barış
    When the operator reverses the payment "Concert" because ""
    Then the operator is told "Say why the transaction is being reversed." about "Reason"

  Scenario: Freezing a wallet, and opening it again
    When the operator freezes the TRY wallet of Ayşe
    Then the operator is told "The wallet is frozen."
    And Ayşe is told "This wallet is frozen. It can neither send nor receive money until our team unlocks it."
    And Ayşe is notified "Your TRY wallet has been frozen."
    When the operator unfreezes the TRY wallet of Ayşe
    Then the operator is told "The wallet can be used again."
    And Ayşe is no longer told "This wallet is frozen. It can neither send nor receive money until our team unlocks it."
    And Ayşe is notified "You can use your TRY wallet again."
