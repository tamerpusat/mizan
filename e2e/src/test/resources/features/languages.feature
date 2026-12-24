Feature: Languages
  The site speaks Turkish, and English to those who prefer it.

  Scenario: A new visitor is addressed in Turkish
    When Ayşe visits the site for the first time
    Then the page of Ayşe is in Turkish
    And Ayşe reads "Hesabı kuruşu kuruşuna tutan cüzdan."

  Scenario: The site remembers the choice of a visitor
    Given Ayşe visits the site for the first time
    When Ayşe switches to English
    Then the page of Ayşe is in English
    And Ayşe reads "A wallet whose books always balance."
    When Ayşe reloads the page
    Then the page of Ayşe is in English

  Scenario Outline: Amounts are written the <language> way
    Given Ayşe has a wallet with 1,234.50 TRY
    When Ayşe switches to <language>
    Then the page of Ayşe is in <language>
    And Ayşe reads "<amount>"

    Examples:
      | language | amount       |
      | Turkish  | 1.234,50 TRY |
      | English  | 1,234.50 TRY |
