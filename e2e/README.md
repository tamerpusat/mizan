# End-to-end tests

They use Mizan the way people do: in Chrome and Firefox, in Turkish and English, on a desktop and on a phone.

## Running them

You need Docker and Java 21.

```bash
docker compose --profile grid up --build --detach
```

```bash
cd e2e
./mvnw verify -Pgrid
```

```bash
./mvnw allure:serve
```

The first command starts the application and a Selenium Grid, the second one runs everything, the third one
opens the report. There is more to choose from:

| Option | What it does |
|---|---|
| `-Dbrowser=firefox` | uses Firefox instead of Chrome |
| `-Dlanguage=en` | uses the interface in English instead of Turkish |
| `-Dgroups=smoke` | runs only the scenarios with the tag `@smoke` |
| `-Dthreads=2` | runs two scenarios at a time instead of four |
| `verify` without `-Pgrid` | uses the browser on this computer, and leaves out the comparison of pictures |
| `-Pmonitoring` instead of `-Pgrid` | looks at [the monitoring](#monitoring) and at nothing else, without any browser |
| `test` instead of `verify` | runs only the tests of the framework itself, without any browser |

All settings are in [e2e.properties](src/main/resources/e2e.properties).

## A scenario

```gherkin
@smoke
Scenario: The connection breaks before the answer arrives
  Given the answer to the next payment of Ayşe gets lost
  When Ayşe sends 100.00 TRY to Barış for "Dinner"
  Then Ayşe is told "The connection was lost, so this payment is not confirmed yet. Send it again unchanged: it will not be paid twice."
  But Barış has 100.00 TRY
  When Ayşe sends the same payment again
  Then Ayşe is told "100.00 TRY sent."
  And Ayşe has 900.00 TRY
  And Barış has 100.00 TRY
```

Ayşe and Barış each have a browser of their own. The connection is really cut, by the browser itself. And
although the scenario is in English, it also runs in Turkish: the framework looks up every quoted text in the
dictionaries of the running application, and expects what a Turkish user would see. A text that the
application can never say is reported as a mistake in the scenario.

## A bank for every scenario

Money comes from a [test bank](../src/TestBank/Mizan.TestBank/Habit.cs) and goes back there, and the bank does what real banks
do on a bad day. When it has to pay, the last four digits of the account tell it what that is. When a customer pays, they
choose it on the payment page. So scenarios about different troubles can run at the same time, against the same bank:

```gherkin
Scenario: The bank loses its first answer
  Given the bank of Ayşe loses its first answer
  When Ayşe withdraws 250.00 TRY
  Then Ayşe is notified after a while "250.00 TRY has arrived in your bank account."
  And Ayşe has 750.00 TRY
```

## How it is built

```mermaid
flowchart TD
    features["<b>features</b><br/>what should happen, in plain words"] --> steps
    steps["<b>steps</b><br/>who does what, and what must be true"] --> pages
    steps --> cast["<b>cast</b><br/>the people of a scenario"]
    cast --> api["<b>api</b><br/>prepares accounts and money"]
    pages["<b>pages</b><br/>where things are on a screen"] --> browser
    browser["<b>browser</b><br/>clicks, reads and waits"] --> grid[("Selenium Grid")]
```

- **The framework (`src/main`) sees, the tests (`src/test`) judge.** Assertion libraries are not even on the
  classpath of the framework.
- **Steps never mention Selenium.** They speak about people, money and screens. When the site is built in
  another way, only `pages` changes.
- **Waiting happens in one class**, [`Ui`](src/main/java/dev/mizan/e2e/browser/Ui.java). A page asks for what it
  needs and gets it as soon as it is there.
- **Objects come from PicoContainer**, a new set for every scenario. Nothing is shared, so nothing can leak
  from one scenario into another.

These are not just intentions. [`ArchitectureTest`](src/test/java/dev/mizan/e2e/framework/ArchitectureTest.java)
fails when a step uses Selenium, when anything calls `Thread.sleep`, or when a variable is shared.

## Pictures

[screens.feature](src/test/resources/features/screens.feature) compares whole pages with pictures that somebody
has approved, and audits them for accessibility (WCAG 2.2 AA, with axe-core). Whatever is different on every
run, such as dates and wallet numbers, is replaced before the picture is taken. The suspicious wallets in the back office
come from [a file](src/test/resources/answers/cases.json), or else those of all other scenarios would be in the picture.

When a page is meant to look different, take new pictures, look at them, and commit them with the change:

```bash
./mvnw verify -Pgrid -Dgroups=screens -Dbaselines.update=true
```

There is one set for every browser and language, so this has to be repeated with the others. A failure shows
the approved picture, the new one and the difference between them in the report.

## Monitoring

A chart that looks for something that nobody measures stays empty, and an alert stays quiet for good. Both look as if
everything were fine. So [monitoring.feature](src/test/resources/features/monitoring.feature) makes a payment and a
withdrawal, asks the running Prometheus for everything that a chart or an alert looks for, and follows both of them through
all services.

```bash
docker compose --profile monitoring up --build --detach
```

```bash
./mvnw verify -Pmonitoring
```

## The report

For every failure, [Allure](https://allurereport.org) shows the step, what was expected, a screenshot of
everyone in the scenario, and the requests that prepared it. Each of these has a `traceparent`. The number in the middle
of it leads to everything that the services did because of the request, if you search for it in Grafana under *Explore*
and *Tempo*. Requests that contain passwords or tokens are left out. Allure adds Google Tag Manager to its pages, and has no setting to leave it out.
