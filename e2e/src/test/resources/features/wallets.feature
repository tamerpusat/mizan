Feature: Wallets
  A customer holds money in wallets, one for each currency.

  @smoke
  Scenario: Opening a wallet
    Given Ayşe has an account
    When Ayşe opens a EUR wallet
    Then Ayşe has 0.00 EUR
    And Ayşe can still open wallets in "TRY, USD, GBP"

  Scenario: Switching between wallets
    Given Ayşe has a wallet with 1,500.00 TRY
    And Ayşe has a wallet with 20.50 EUR
    Then Ayşe has 20.50 EUR
    And Ayşe has 1,500.00 TRY

  Scenario Outline: Adding <money>, typed as "<typed>"
    Given Ayşe has a TRY wallet
    When Ayşe adds "<typed>" to the TRY wallet
    Then Ayşe is told "<money> added."
    And Ayşe has <money>
    And Ayşe is notified "<money> was added to your wallet."

    Examples:
      | typed  | money        |
      | 1500   | 1,500.00 TRY |
      | 249.5  | 249.50 TRY   |
      | 249,50 | 249.50 TRY   |

  Scenario Outline: "<typed>" is not an amount that can be added
    Given Ayşe has a TRY wallet
    When Ayşe adds "<typed>" to the TRY wallet
    Then Ayşe is told "<reason>" about "Amount in TRY"
    And Ayşe has 0.00 TRY

    Examples:
      | typed      | reason                                                      |
      |            | Enter an amount like 250.75, without a thousands separator. |
      | 1.250      | Enter an amount like 250.75, without a thousands separator. |
      | 0          | The amount must be greater than zero.                       |
      | 1000000.01 | The amount can be at most 1,000,000.00.                     |

  Scenario: A long history comes in parts
    Given Ayşe has a TRY wallet
    And Ayşe has added 1.00 TRY 12 times
    Then the statement of Ayşe shows 10 entries
    When Ayşe loads the older entries
    Then the statement of Ayşe shows 12 entries
    And there are no older entries for Ayşe
