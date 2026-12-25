Feature: Adding money
  Customers pay on the page of their bank. The money is in the wallet as soon as the bank says that it has arrived, and not
  a moment earlier.

  Background:
    Given Ayşe has a TRY wallet

  Rule: What a customer pays at the bank is in the wallet a moment later

    Scenario Outline: Adding <money>, typed as "<typed>"
      When Ayşe adds "<typed>" to the TRY wallet
      Then the bank asks Ayşe for <money>
      When Ayşe pays at the bank
      Then Ayşe is told "<money> added."
      And Ayşe has <money>
      And Ayşe is notified "<money> was added to your wallet."

      @smoke
      Examples:
        | typed | money        |
        | 1500  | 1,500.00 TRY |

      Examples:
        | typed  | money      |
        | 249.5  | 249.50 TRY |
        | 249,50 | 249.50 TRY |

    Scenario: The money goes into the wallet for which it was paid
      Given Ayşe has a EUR wallet
      When Ayşe adds "20" to the EUR wallet
      And Ayşe pays at the bank
      Then Ayşe is told "20.00 EUR added."
      And the open wallet of Ayşe has 20.00 EUR
      And Ayşe has 0.00 TRY

  Rule: Without a payment nothing happens

    Scenario: Changing one's mind at the bank
      Given Ayşe adds "250" to the TRY wallet
      When Ayşe cancels at the bank
      Then Ayşe is told "The payment was not completed. No money has left your account."
      And Ayşe has 0.00 TRY

    Scenario: The bank does not accept the payment
      Given the bank of Ayşe finds out that the account is closed
      And Ayşe adds "250" to the TRY wallet
      When Ayşe pays at the bank
      Then Ayşe is told "The payment was not completed. No money has left your account."
      And Ayşe has 0.00 TRY

  Rule: Whatever goes wrong on the way, the money arrives once

    Scenario: The bank forgets to report the payment, and the customer gets impatient
      Given Ayşe has a EUR wallet
      And the bank of Ayşe forgets to report what it has done
      When Ayşe adds "20" to the EUR wallet
      And Ayşe pays at the bank
      Then Ayşe is told "Waiting for the bank to confirm your payment…"
      And the open wallet of Ayşe has 0.00 EUR
      When Ayşe reloads the page
      Then Ayşe is told after a while "20.00 EUR added."
      And the open wallet of Ayşe has 20.00 EUR

    Scenario: The bank reports the payment twice
      Given the bank of Ayşe reports everything twice
      And Ayşe adds "250" to the TRY wallet
      When Ayşe pays at the bank
      Then Ayşe is told "250.00 TRY added."
      And Ayşe has 250.00 TRY

  Rule: Nobody is sent to the bank with an amount that makes no sense

    Scenario Outline: "<typed>" is not an amount that can be added
      When Ayşe adds "<typed>" to the TRY wallet
      Then Ayşe is told "<reason>" about "Amount in TRY"
      And Ayşe has 0.00 TRY

      Examples:
        | typed      | reason                                                      |
        |            | Enter an amount like 250.75, without a thousands separator. |
        | 1.250      | Enter an amount like 250.75, without a thousands separator. |
        | 0          | The amount must be greater than zero.                       |
        | 1000000.01 | The amount can be at most 1,000,000.00.                     |

    Scenario: A frozen wallet
      Given the TRY wallet of Ayşe is frozen
      When Ayşe adds "250" to the TRY wallet
      Then Ayşe is told "The wallet is frozen. Contact support to use it again."
