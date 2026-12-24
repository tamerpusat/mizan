# 10. How the end-to-end tests are built

## Context

Tests in a browser are the only ones that see what a customer sees. They are also slow, and they have a bad
reputation for failing without a reason. A suite that cries wolf is soon ignored, and then it is worthless.

## Decision

**Java, Selenium and Cucumber**, in a Maven project of their own (`e2e`), which knows the application only
from the outside. [Its README](../../e2e/README.md) describes the structure.

- **No scenario depends on another one.** Each one invents its own customers and prepares them through the API.
  So all of them can run in parallel, in random order, against a database that is never emptied.
- **No sleeping and no retries.** One class waits, and only for something specific. A test that fails now and
  then is a bug in the test or in the application, and is treated like one. (The first one that this suite
  found was in the application: the second half of a slow double click replaced "100.00 TRY sent" by an error.)
- **One set of scenarios for both languages.** Scenarios quote the interface in English, and the framework
  looks up the translation in the dictionaries of the running application.
- **Pictures are compared pixel by pixel**, and only on a Selenium Grid. Its browsers come from pinned images,
  so they draw the same thing on every computer.
- **Cucumber runs on the JUnit Platform.** Its TestNG runner is deprecated and will be removed. TestNG runs
  the tests of the framework itself.

## Alternatives

- **Playwright** starts faster and has picture comparison built in. Selenium speaks the W3C standard to the
  browsers that people really use, runs on every Grid and cloud provider, and with WebDriver BiDi it can now
  do what used to be the reason to leave it, such as cutting a connection in the middle of a request.
- **A service for visual tests** such as Percy or Applitools hides differences that do not matter. With
  browsers that always draw the same, there are none to hide.

## Consequences

An update of the browser images can change pictures. Then somebody has to look at them and approve them, in
the same pull request.
