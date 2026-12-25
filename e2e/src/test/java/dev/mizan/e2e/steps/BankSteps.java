package dev.mizan.e2e.steps;

import static dev.mizan.e2e.glue.Eventually.eventually;
import static org.assertj.core.api.Assertions.assertThat;

import dev.mizan.e2e.api.MizanApi;
import dev.mizan.e2e.cast.BankAccount;
import dev.mizan.e2e.cast.Person;
import dev.mizan.e2e.text.Money;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import java.time.Duration;
import lombok.RequiredArgsConstructor;

/** Money that comes from a bank or goes there, and whatever the bank makes of it. */
@RequiredArgsConstructor
public final class BankSteps {
    /** A bank needs a moment, and one that forgets to report is only asked after ten seconds. */
    private static final Duration PATIENCE_WITH_A_BANK = Duration.ofSeconds(40);

    private final MizanApi api;

    @Given("the bank of {person} {habit}")
    public void bankOf(Person customer, BankAccount account) {
        customer.bankAccount(account);
    }

    @Given("{person} has withdrawn {money}")
    public void hasWithdrawn(Person person, Money money) {
        api.withdraw(
                person.account(),
                person.wallet(money.currency()),
                money,
                person.bankAccount().iban());
    }

    @When("{person} withdraws {money}")
    public void withdraws(Person person, Money money) {
        withdraws(person, money, person.bankAccount().iban());
    }

    @When("{person} withdraws {money} to the IBAN {string}")
    public void withdraws(Person person, Money money, String iban) {
        person.walletsPage().select(money.currency()).withdraw(money.amount().toPlainString(), iban);
    }

    @When("{person} pays at the bank")
    public void pays(Person person) {
        person.paymentPage().pay(person.bankAccount().code());
    }

    @When("{person} cancels at the bank")
    public void cancels(Person person) {
        person.paymentPage().cancel();
    }

    @Then("the bank asks {person} for {money}")
    public void asksFor(Person person, Money expected) {
        eventually(person.paymentPage(), page -> assertThat(page.amount()).isEqualTo(expected));
    }

    @Then("{person} is told after a while {text}")
    public void isToldAfterAWhile(Person person, String message) {
        eventually(
                person.screen(),
                PATIENCE_WITH_A_BANK,
                screen -> assertThat(screen.messages()).contains(message));
    }

    @Then("{person} is notified after a while {text}")
    public void isNotifiedAfterAWhile(Person person, String news) {
        eventually(
                person.walletsPage(),
                PATIENCE_WITH_A_BANK,
                page -> assertThat(page.notifications()).contains(news));
    }

    @Then("{person} sees what the bank has made of the withdrawal: {text}")
    public void seesProgress(Person operator, String progress) {
        eventually(
                operator.operationsPage(),
                PATIENCE_WITH_A_BANK,
                page -> assertThat(page.progressOfWithdrawals()).containsExactly(progress));
    }
}
