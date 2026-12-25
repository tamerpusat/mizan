@monitoring
Feature: Monitoring
  A chart that looks for something that nobody measures stays empty, and an alert stays quiet for good. Both look as
  if everything were fine, until the day on which somebody needs them.

  Background:
    Given Ayşe has a wallet with 1,000.00 TRY
    And Barış has a TRY wallet
    And Ayşe has sent 100.00 TRY to Barış for "Dinner"

  Scenario: The dashboard
    Given Barış has tried in vain to send 100.01 TRY to Ayşe
    And Ayşe has withdrawn 50.00 TRY
    Then every chart finds what it looks for

  Scenario: The alerts
    Then every alert finds what it looks for

  Scenario: The way of a payment through all services
    Then the trace of this payment leads through "gateway, ledger, notifications, risk"

  Scenario: The way of a withdrawal to the bank and back
    Given the bank of Ayşe says that the account is somebody else's
    And Ayşe has withdrawn 50.00 TRY
    Then the trace of this payment leads through "gateway, ledger, notifications, risk, banking"
