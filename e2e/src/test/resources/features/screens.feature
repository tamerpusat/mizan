@screens
Feature: Screens
  Every screen looks the way that somebody has approved, and can be used by everyone. That is checked by
  comparing it with a picture, and by an audit against the accessibility guidelines WCAG 2.2.

  Scenario Outline: Signing in, on a <device>
    Given Ayşe uses a <device>
    When Ayşe visits the site
    Then the screen of Ayşe is accessible
    And the screen of Ayşe looks like the approved picture "sign-in-<device>"

    Examples:
      | device  |
      | desktop |
      | phone   |

  Scenario: Creating an account, with mistakes
    When Ayşe tries to create an account without filling in the form
    Then Ayşe is told "Choose a password." about "Password, at least 10 characters"
    And the screen of Ayşe is accessible
    And the screen of Ayşe looks like the approved picture "registration-with-mistakes-desktop"

  Scenario Outline: The wallets of a customer, on a <device>
    Given Ayşe uses a <device>
    And Ayşe has a wallet with 1,749.50 TRY
    And Barış has a wallet with 300.00 TRY
    And Ayşe has sent 750.00 TRY to Barış for "Rent"
    And Barış has sent 120.00 TRY to Ayşe for "Concert"
    When Ayşe is notified "You received 120.00 TRY from Barış."
    Then the screen of Ayşe is accessible
    And the screen of Ayşe looks like the approved picture "wallets-<device>"

    Examples:
      | device  |
      | desktop |
      | phone   |

  Scenario Outline: Paying at the bank, on a <device>
    Given Ayşe uses a <device>
    And Ayşe has a TRY wallet
    When Ayşe adds "1250.50" to the TRY wallet
    Then the bank asks Ayşe for 1,250.50 TRY
    And the screen of Ayşe is accessible
    And the screen of Ayşe looks like the approved picture "payment-<device>"

    Examples:
      | device  |
      | desktop |
      | phone   |

  Scenario: Withdrawing money, on a phone
    Given Ayşe uses a phone
    And Ayşe has a wallet with 1,000.00 TRY
    When Ayşe withdraws 250.00 TRY
    Then Ayşe is notified after a while "250.00 TRY has arrived in your bank account."
    And the statement of Ayşe starts with
      | Withdrawal  | TR45 … 0001 | -250.00   | Arrived at the bank |
      | Money added |             | +1,000.00 |                     |
    And the screen of Ayşe is accessible
    And the screen of Ayşe looks like the approved picture "withdrawal-phone"

  Scenario Outline: The back office, on a <device>
    Given the operator uses a <device>
    And the operator always sees the same books of the bank
    And the operator always sees the same suspicious wallets
    And Ayşe has a wallet with 500.00 TRY
    And Barış has a TRY wallet
    And Ayşe has sent 120.00 TRY to Barış for "Concert"
    When the operator looks up the TRY wallet of Barış
    Then the operator only sees the payment "Concert"
    And the operator sees the stamp "Balanced"
    And the operator sees the stamp "Differs" on the books of the bank
    And the screen of the operator is accessible
    And the screen of the operator looks like the approved picture "back-office-<device>"

    Examples:
      | device  |
      | desktop |
      | phone   |

  Scenario: Reversing a payment
    Given Ayşe has a wallet with 500.00 TRY
    And Barış has a TRY wallet
    And Ayşe has sent 120.00 TRY to Barış for "Concert"
    And the operator looks up the TRY wallet of Barış
    When the operator starts to reverse the payment "Concert"
    Then the screen of the operator is accessible
