Feature: Withdrawals
  Customers can have their money paid out to their own account at a bank. A bank takes its time, and now and then it loses
  an answer or repeats itself. The money must neither get lost because of that nor be paid out twice.

  Background:
    Given Ayşe has a wallet with 1,000.00 TRY

  Rule: The money leaves the wallet at once, and somebody says when it has arrived

    @smoke
    Scenario: The bank pays
      When Ayşe withdraws 250.75 TRY
      Then Ayşe is told "250.75 TRY is on its way to your bank. We will tell you when it has arrived."
      And Ayşe has 749.25 TRY
      And Ayşe is notified after a while "250.75 TRY has arrived in your bank account."
      And the statement of Ayşe starts with
        | Withdrawal  | TR45 … 0001 | -250.75   | Arrived at the bank |
        | Money added |             | +1,000.00 |                     |

  Rule: What the bank cannot pay out comes back, with the reason

    Scenario Outline: The bank <finds a problem>
      Given the bank of Ayşe <finds a problem>
      When Ayşe withdraws 250.00 TRY
      Then Ayşe is notified after a while "250.00 TRY could not be paid into your bank account and is back in your wallet. <reason>"
      And Ayşe has 1,000.00 TRY
      And the statement of Ayşe starts with
        | Withdrawal returned | <account> | +250.00   |                                                |
        | Withdrawal          | <account> | -250.00   | The bank could not pay it out, so it came back |
        | Money added         |           | +1,000.00 |                                                |

      Examples:
        | finds a problem                          | account     | reason                                           |
        | finds out that the account is closed     | TR18 … 0002 | The bank says that the account is closed.        |
        | says that the account is somebody else's | TR07 … 0006 | The account seems to be in somebody else’s name. |

  Rule: Whatever goes wrong on the way, the money arrives once

    Scenario Outline: The bank <has a bad day>
      Given the bank of Ayşe <has a bad day>
      When Ayşe withdraws 250.00 TRY
      Then Ayşe is notified after a while "250.00 TRY has arrived in your bank account."
      And Ayşe has 750.00 TRY

      Examples:
        | has a bad day                      |
        | loses its first answer             |
        | forgets to report what it has done |
        | reports everything twice           |

  Rule: A mistake is noticed before any money moves

    Scenario: A typing mistake in the number of the account
      When Ayşe withdraws 250.00 TRY to the IBAN "TR45 0099 9000 0000 0000 0000 02"
      Then Ayşe is told "This is not a valid IBAN. Check it for typing mistakes." about "IBAN"
      And Ayşe has 1,000.00 TRY

    Scenario: More than there is
      When Ayşe withdraws 1,000.01 TRY
      Then Ayşe is told "There is not enough money in the wallet."
      And Ayşe has 1,000.00 TRY

  Rule: The books always say where the money is

    Scenario: The back office sees what has become of it
      Given Ayşe has withdrawn 250.00 TRY
      When the operator looks up the TRY wallet of Ayşe
      Then the operator sees what the bank has made of the withdrawal: "Arrived at the bank"
      And the operator sees the stamp "Balanced"
