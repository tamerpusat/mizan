Feature: Accounts
  Everyone can become a customer, and only the owner of an account gets in.

  Rule: Anyone can create an account

    @smoke
    Scenario: A new customer
      When Ayşe creates an account
      Then Ayşe is signed in
      And Ayşe sees the heading "Open your first wallet"

    Scenario: Every email address has one account
      Given Barış has an account
      When Ayşe tries to create an account with the email address of Barış
      Then Ayşe is told "An account with this email address already exists."

    Scenario: The form says what is missing, next to the field
      When Ayşe tries to create an account without filling in the form
      Then Ayşe is told "Enter your full name." about "Full name"
      And Ayşe is told "Enter your email address." about "Email address"
      And Ayşe is told "Choose a password." about "Password, at least 10 characters"

  Rule: Only the owner can sign in

    @smoke
    Scenario: The right password
      Given Ayşe has an account
      When Ayşe signs in
      Then Ayşe is signed in

    Scenario: A wrong password
      Given Ayşe has an account
      When Ayşe signs in with the password "not my password"
      Then Ayşe is told "The email address or password is incorrect."

    Scenario: The answer does not reveal who is a customer
      When Ayşe signs in without having an account
      Then Ayşe is told "The email address or password is incorrect."

  Rule: A session ends for good

    Scenario: Signing out
      Given Ayşe is looking at the site
      When Ayşe signs out
      And Ayşe reloads the page
      Then Ayşe has to sign in

    Scenario: A session that has expired
      Given Ayşe is looking at the site
      When the session of Ayşe expires
      Then Ayşe has to sign in
      And Ayşe is told "Your session has expired. Sign in again to continue."
