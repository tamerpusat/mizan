package dev.mizan.e2e.steps;

import static dev.mizan.e2e.glue.Eventually.eventually;
import static org.assertj.core.api.Assertions.assertThat;

import dev.mizan.e2e.cast.Person;
import dev.mizan.e2e.text.Language;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;

public final class LanguageSteps {

    @When("{person} visits the site for the first time")
    public void visitsForTheFirstTime(Person person) {
        person.newBrowser().visitForTheFirstTime();
    }

    @When("{person} switches to {language}")
    public void switchesTo(Person person, Language language) {
        person.screen().switchTo(language);
    }

    @Then("the page of {person} is in {language}")
    public void pageIsIn(Person person, Language language) {
        eventually(
                person.browser(),
                browser -> assertThat(browser.declaredLanguage()).isEqualTo(language.code()));
    }

    /** Takes the text as it is, because here it matters which language it is in. */
    @Then("{person} reads {string}")
    public void reads(Person person, String text) {
        eventually(person.screen(), screen -> assertThat(screen.text()).contains(text));
    }
}
