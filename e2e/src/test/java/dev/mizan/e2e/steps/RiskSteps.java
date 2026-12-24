package dev.mizan.e2e.steps;

import static dev.mizan.e2e.glue.Eventually.eventually;
import static org.assertj.core.api.Assertions.assertThat;

import dev.mizan.e2e.cast.Person;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;

/** Suspicious wallets, and what is decided about them. */
public final class RiskSteps {
    private static final String CASES = "/api/v1/risk/cases";
    private static final String FIRST_OF_THEM = "MZ00000000000001";

    /** Otherwise the wallets of all other scenarios would be in the picture as well. */
    @Given("{person} always sees the same suspicious wallets")
    public void alwaysSeesTheSame(Person operator) {
        operator.startBrowser(browser -> browser.answerAlways(CASES, read("/answers/cases.json")));
        eventually(
                operator.operationsPage(),
                page -> assertThat(page.suspicionsAbout(FIRST_OF_THEM)).hasSize(1));
    }

    @Given("{person} cannot reach the suspicious wallets")
    public void cannotReach(Person operator) {
        operator.startBrowser(browser -> browser.cutOff(CASES));
    }

    @When("{person} confirms the suspicion about the {currency} wallet of {person}")
    public void confirms(Person operator, String currency, Person owner) {
        operator.operationsPage().confirmSuspicionAbout(owner.wallet(currency).number());
    }

    @When("{person} dismisses the suspicion about the {currency} wallet of {person}")
    public void dismisses(Person operator, String currency, Person owner) {
        operator.operationsPage().dismissSuspicionAbout(owner.wallet(currency).number());
    }

    @Then("{person} sees why the {currency} wallet of {person} is suspicious: {text}")
    public void seesWhy(Person operator, String currency, Person owner, String reason) {
        eventually(
                operator.operationsPage(),
                page -> assertThat(page.suspicionsAbout(owner.wallet(currency).number()))
                        .containsExactly(reason));
    }

    @Then("{person} sees no suspicion about the {currency} wallet of {person}")
    public void seesNone(Person operator, String currency, Person owner) {
        eventually(
                operator.operationsPage(),
                page -> assertThat(page.suspicionsAbout(owner.wallet(currency).number()))
                        .isEmpty());
    }

    private static String read(String resource) {
        try (var content = RiskSteps.class.getResourceAsStream(resource)) {
            return new String(content.readAllBytes(), StandardCharsets.UTF_8);
        } catch (IOException e) {
            throw new UncheckedIOException(e);
        }
    }
}
