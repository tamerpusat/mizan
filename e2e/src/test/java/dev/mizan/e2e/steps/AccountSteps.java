package dev.mizan.e2e.steps;

import static dev.mizan.e2e.glue.Eventually.eventually;
import static org.assertj.core.api.Assertions.assertThat;

import dev.mizan.e2e.cast.Person;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;

public final class AccountSteps {

    @Given("{person} has an account")
    public void hasAccount(Person person) {
        person.account();
    }

    @Given("{person} is looking at the site")
    public void isLookingAtTheSite(Person person) {
        person.browser();
        isSignedIn(person);
    }

    @When("{person} creates an account")
    public void createsAccount(Person person) {
        person.signInPage().register(person.name(), person.email(), person.password());
    }

    @When("{person} tries to create an account with the email address of {person}")
    public void createsAccountWithEmailOf(Person person, Person owner) {
        person.signInPage().register(person.name(), owner.email(), person.password());
    }

    @When("{person} tries to create an account without filling in the form")
    public void createsAccountWithEmptyForm(Person person) {
        person.signInPage().register("", "", "");
    }

    @When("{person} signs in")
    @When("{person} signs in without having an account")
    public void signsIn(Person person) {
        person.signInPage().signIn(person.email(), person.password());
    }

    @When("{person} signs in with the password {string}")
    public void signsInWith(Person person, String password) {
        person.signInPage().signIn(person.email(), password);
    }

    @When("{person} signs out")
    public void signsOut(Person person) {
        person.screen().signOut();
    }

    @When("the session of {person} expires")
    public void sessionExpires(Person person) {
        person.browser().expireSession();
    }

    @Then("{person} is signed in")
    public void isSignedIn(Person person) {
        eventually(person.screen(), screen -> assertThat(screen.currentUser()).isEqualTo(person.name()));
    }

    @Then("{person} has to sign in")
    public void hasToSignIn(Person person) {
        eventually(
                person.signInPage(),
                page -> assertThat(page.isOpen())
                        .as("the form to sign in is open")
                        .isTrue());
    }
}
