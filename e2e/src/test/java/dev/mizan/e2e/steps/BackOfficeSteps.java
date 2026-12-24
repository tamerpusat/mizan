package dev.mizan.e2e.steps;

import static dev.mizan.e2e.glue.Eventually.eventually;
import static org.assertj.core.api.Assertions.assertThat;

import dev.mizan.e2e.api.MizanApi;
import dev.mizan.e2e.cast.Cast;
import dev.mizan.e2e.cast.Person;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import lombok.RequiredArgsConstructor;

@RequiredArgsConstructor
public final class BackOfficeSteps {
    private final MizanApi api;
    private final Cast cast;

    @Given("the {currency} wallet of {person} is frozen")
    public void isFrozen(String currency, Person owner) {
        api.freeze(cast.called(Cast.OPERATOR).account(), owner.wallet(currency));
    }

    @When("{person} looks up the {currency} wallet of {person}")
    public void looksUp(Person operator, String currency, Person owner) {
        looksUp(operator, owner.wallet(currency).number());
    }

    @When("{person} looks up the wallet number {string}")
    public void looksUp(Person operator, String walletNumber) {
        operator.operationsPage().lookUp(walletNumber);
    }

    @When("{person} starts to reverse the payment {string}")
    public void startsToReverse(Person operator, String payment) {
        operator.operationsPage().startReversal(payment);
    }

    @When("{person} reverses the payment {string} because {string}")
    public void reverses(Person operator, String payment, String reason) {
        startsToReverse(operator, payment);
        operator.operationsPage().confirmReversal(reason);
    }

    @When("{person} freezes the {currency} wallet of {person}")
    public void freezes(Person operator, String currency, Person owner) {
        operator.operationsPage().freeze(owner.wallet(currency).number());
    }

    @When("{person} unfreezes the {currency} wallet of {person}")
    public void unfreezes(Person operator, String currency, Person owner) {
        operator.operationsPage().unfreeze(owner.wallet(currency).number());
    }

    @Then("{person} sees the stamp {text}")
    public void seesStamp(Person operator, String verdict) {
        // The design prints it in capitals.
        eventually(operator.operationsPage(), page -> assertThat(page.verdict()).isEqualToIgnoringCase(verdict));
    }

    @Then("{person} only sees the payment {string}")
    public void onlySees(Person operator, String payment) {
        eventually(
                operator.operationsPage(),
                page -> assertThat(page.transactions()).containsExactly(payment));
    }

    @Then("{person} sees no payments")
    public void seesNoPayments(Person operator) {
        eventually(
                operator.operationsPage(),
                page -> assertThat(page.transactions()).isEmpty());
    }

    @Then("{person} sees that the payment {string} is reversed")
    public void isReversed(Person operator, String payment) {
        eventually(
                operator.operationsPage(),
                page -> assertThat(page.isReversed(payment))
                        .as("'%s' is marked as reversed", payment)
                        .isTrue());
    }
}
