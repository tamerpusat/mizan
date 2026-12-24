package dev.mizan.e2e.steps;

import static dev.mizan.e2e.glue.Eventually.eventually;
import static org.assertj.core.api.Assertions.assertThat;

import dev.mizan.e2e.api.MizanApi;
import dev.mizan.e2e.cast.Person;
import dev.mizan.e2e.pages.StatementLine;
import dev.mizan.e2e.text.Money;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import java.util.List;
import lombok.RequiredArgsConstructor;

@RequiredArgsConstructor
public final class WalletSteps {
    private static final String NOTIFICATIONS = "/api/v1/notifications";

    private final MizanApi api;

    @Given("{person} has a(n) {currency} wallet")
    public void hasWallet(Person person, String currency) {
        person.wallet(currency);
    }

    @Given("{person} has a wallet with {money}")
    @Given("{person} has added {money}")
    public void hasWalletWith(Person person, Money money) {
        api.deposit(person.account(), person.wallet(money.currency()), money);
    }

    @Given("{person} has added {money} {int} times")
    public void hasAdded(Person person, Money money, int times) {
        for (var i = 0; i < times; i++) {
            hasWalletWith(person, money);
        }
    }

    @Given("the notifications of {person} cannot be reached")
    public void notificationsCannotBeReached(Person person) {
        person.browser().cutOff(NOTIFICATIONS);
    }

    @When("the notifications of {person} can be reached again")
    public void notificationsCanBeReachedAgain(Person person) {
        person.browser().reconnect(NOTIFICATIONS);
    }

    @When("{person} opens a(n) {currency} wallet")
    public void opensWallet(Person person, String currency) {
        person.walletsPage().open(currency);
    }

    /** The amount is typed just as it is written in the scenario, so that all ways of typing it can be tried. */
    @When("{person} adds {string} to the {currency} wallet")
    public void addsMoney(Person person, String amount, String currency) {
        person.walletsPage().select(currency).deposit(amount);
    }

    @When("{person} loads the older entries")
    public void loadsOlderEntries(Person person) {
        person.walletsPage().loadOlderEntries();
    }

    @Then("{person} has {money}")
    public void has(Person person, Money expected) {
        eventually(
                person.walletsPage().select(expected.currency()),
                page -> assertThat(page.balance()).isEqualTo(expected));
    }

    @Then("{person} can still open wallets in {string}")
    public void canStillOpenWalletsIn(Person person, String currencies) {
        eventually(
                person.walletsPage(),
                page -> assertThat(page.currenciesOnOffer()).containsExactly(currencies.split(", ")));
    }

    @Then("{person} is notified {text}")
    public void isNotified(Person person, String news) {
        eventually(
                person.walletsPage(), page -> assertThat(page.notifications()).contains(news));
    }

    @Then("the statement of {person} starts with")
    public void statementStartsWith(Person person, List<StatementLine> newestLines) {
        eventually(
                person.walletsPage(),
                page -> assertThat(page.statement()).startsWith(newestLines.toArray(StatementLine[]::new)));
    }

    @Then("the statement of {person} shows {int} entries")
    public void statementShows(Person person, int entries) {
        eventually(person.walletsPage(), page -> assertThat(page.statement()).hasSize(entries));
    }

    @Then("there are no older entries for {person}")
    public void noOlderEntries(Person person) {
        eventually(
                person.walletsPage(),
                page -> assertThat(page.hasOlderEntries())
                        .as("older entries are on offer")
                        .isFalse());
    }
}
