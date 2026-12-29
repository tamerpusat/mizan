package dev.mizan.e2e.steps;

import static dev.mizan.e2e.glue.Eventually.eventually;
import static org.assertj.core.api.Assertions.assertThat;

import dev.mizan.e2e.cast.Person;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;

/** The ledger next to the books of the bank. */
public final class ReconciliationSteps {
    private static final String BANK = "/api/v1/operations/bank";

    /** Otherwise the money of all other scenarios would be in the picture as well. */
    @Given("{person} always sees the same books of the bank")
    public void alwaysSeesTheSame(Person operator) {
        operator.prepareBrowser(browser -> browser.answerAlways(BANK, Answers.read("bank")));
    }

    @When("{person} asks the bank for its books")
    public void asksTheBank(Person operator) {
        operator.reconciliationPanel().askBank();
    }

    @When("{person} takes the money back from the {currency} wallet of {person} because {string}")
    public void takesBack(Person operator, String currency, Person owner, String reason) {
        operator.reconciliationPanel().takeBackFrom(owner.wallet(currency).number(), reason);
    }

    @When("{person} explains the difference about the {currency} wallet of {person} with {string}")
    public void explains(Person operator, String currency, Person owner, String note) {
        operator.reconciliationPanel()
                .explainDifferenceAbout(owner.wallet(currency).number(), note);
    }

    @Then("{person} sees what is different about the {currency} wallet of {person}: {text}")
    public void seesDifference(Person operator, String currency, Person owner, String meaning) {
        eventually(
                operator.reconciliationPanel(),
                panel -> assertThat(
                                panel.differencesAbout(owner.wallet(currency).number()))
                        .containsExactly(meaning));
    }

    @Then("{person} sees no difference about the {currency} wallet of {person}")
    public void seesNoDifference(Person operator, String currency, Person owner) {
        eventually(
                operator.reconciliationPanel(),
                panel -> assertThat(
                                panel.differencesAbout(owner.wallet(currency).number()))
                        .isEmpty());
    }

    @Then("{person} sees the explanation {string} about the {currency} wallet of {person}")
    public void seesExplanation(Person operator, String note, String currency, Person owner) {
        eventually(
                operator.reconciliationPanel(),
                panel -> assertThat(
                                panel.explanationsAbout(owner.wallet(currency).number()))
                        .containsExactly(note));
    }

    @Then("{person} sees the stamp {text} on the books of the bank")
    public void seesStamp(Person operator, String verdict) {
        // The design prints it in capitals.
        eventually(
                operator.reconciliationPanel(),
                panel -> assertThat(panel.verdict()).isEqualToIgnoringCase(verdict));
    }
}
