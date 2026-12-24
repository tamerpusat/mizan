package dev.mizan.e2e.steps;

import static dev.mizan.e2e.glue.Eventually.eventually;
import static org.assertj.core.api.Assertions.assertThat;

import dev.mizan.e2e.browser.Device;
import dev.mizan.e2e.cast.Person;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;

/** What everyone can see and do on any screen. */
public final class ScreenSteps {

    @Given("{person} uses a {device}")
    public void uses(Person person, Device device) {
        person.device(device);
    }

    @When("{person} visits the site")
    public void visits(Person person) {
        person.signInPage();
    }

    @When("{person} reloads the page")
    public void reloads(Person person) {
        person.browser().reload();
    }

    @Then("{person} sees the heading {text}")
    public void seesHeading(Person person, String heading) {
        eventually(person.screen(), screen -> assertThat(screen.heading()).isEqualTo(heading));
    }

    @Then("{person} sees the hint {text}")
    public void seesHint(Person person, String hint) {
        eventually(person.screen(), screen -> assertThat(screen.text()).contains(hint));
    }

    @Then("{person} is told {text}")
    public void isTold(Person person, String message) {
        eventually(person.screen(), screen -> assertThat(screen.messages()).contains(message));
    }

    @Then("{person} is told {text} about {text}")
    public void isToldAbout(Person person, String message, String fieldLabel) {
        eventually(
                person.screen(),
                screen -> assertThat(screen.messagesAbout(fieldLabel)).containsExactly(message));
    }

    @Then("{person} is no longer told {text}")
    public void isNoLongerTold(Person person, String message) {
        eventually(person.screen(), screen -> assertThat(screen.messages()).doesNotContain(message));
    }
}
