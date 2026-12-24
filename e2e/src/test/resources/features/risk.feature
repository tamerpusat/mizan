Feature: Suspicious wallets
  Stolen money often goes through the wallets of people who are paid for it. It has to be stopped before it is gone,
  and whoever has done nothing wrong has to get their wallet back.

  Rule: Whoever passes a lot of money on at once is stopped until somebody has looked at it

    Background:
      Given Ayşe has a wallet with 20,000.00 TRY
      And Ayşe has sent 15,000.00 TRY to Can for "Car"
      And Can has sent 14,900.00 TRY to Elif for "Loan"

    @smoke
    Scenario: There is a good reason for it
      Then the operator sees why the TRY wallet of Can is suspicious: "Received 15,000.00 TRY within an hour, and passed on 14,900.00 TRY of it at once."
      And Can is notified "Your TRY wallet has been frozen."
      When the operator dismisses the suspicion about the TRY wallet of Can
      Then the operator sees no suspicion about the TRY wallet of Can
      And Can is notified "You can use your TRY wallet again."
      When Can sends 50.00 TRY to Elif for "Lunch"
      Then Can is told "50.00 TRY sent."

    Scenario: There is no good reason for it
      When the operator confirms the suspicion about the TRY wallet of Can
      Then the operator sees no suspicion about the TRY wallet of Can
      And Can is told "This wallet is frozen. It can neither send nor receive money until our team unlocks it."
      When Can sends 50.00 TRY to Elif for "Lunch"
      Then Can is told "The wallet is frozen. Contact support to use it again."

  Rule: In less urgent cases, nobody is stopped before somebody has decided

    Scenario: A large amount may have been split
      Given Ayşe has a wallet with 30,000.00 TRY
      And Ayşe has sent 9,500.00 TRY to Barış for "Car, part 1"
      And Ayşe has sent 9,500.00 TRY to Barış for "Car, part 2"
      And Ayşe has sent 9,500.00 TRY to Barış for "Car, part 3"
      Then the operator sees why the TRY wallet of Ayşe is suspicious: "A large amount may have been split: 28,500.00 TRY left in 3 payments within 24 hours."
      When Ayşe sends 50.00 TRY to Barış for "Lunch"
      Then Ayşe is told "50.00 TRY sent."
      When the operator confirms the suspicion about the TRY wallet of Ayşe
      Then Ayşe is told "This wallet is frozen. It can neither send nor receive money until our team unlocks it."

  Rule: The back office goes on, even when nobody looks for suspicious wallets

    Scenario: The suspicious wallets are away
      Given Ayşe has a wallet with 500.00 TRY
      And the operator cannot reach the suspicious wallets
      Then the operator is told "Suspicious wallets cannot be shown right now. Payments are not affected."
      And the operator sees the stamp "Balanced"
