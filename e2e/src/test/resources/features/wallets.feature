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

  Scenario: A long history comes in parts
    Given Ayşe has a TRY wallet
    And Ayşe has added 1.00 TRY 12 times
    Then the statement of Ayşe shows 10 entries
    When Ayşe loads the older entries
    Then the statement of Ayşe shows 12 entries
    And there are no older entries for Ayşe
