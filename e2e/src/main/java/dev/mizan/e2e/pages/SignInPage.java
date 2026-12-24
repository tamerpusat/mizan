package dev.mizan.e2e.pages;

import static dev.mizan.e2e.browser.Ui.testId;

import dev.mizan.e2e.browser.Ui;
import lombok.RequiredArgsConstructor;
import org.openqa.selenium.By;

/** What everyone sees who is not signed in: the door, for those who have an account and those who want one. */
@RequiredArgsConstructor
public final class SignInPage {
    private static final By FULL_NAME = testId("auth-name");
    private static final By EMAIL = testId("auth-email");
    private static final By PASSWORD = testId("auth-password");
    private static final By SUBMIT = testId("auth-submit");
    private static final By OTHER_FORM = testId("auth-switch");

    private final Ui ui;

    public boolean isOpen() {
        return ui.shows(PASSWORD);
    }

    public void signIn(String email, String password) {
        ui.type(EMAIL, email);
        ui.type(PASSWORD, password);
        ui.click(SUBMIT);
    }

    public void register(String fullName, String email, String password) {
        ui.click(OTHER_FORM);
        ui.type(FULL_NAME, fullName);
        ui.type(EMAIL, email);
        ui.type(PASSWORD, password);
        ui.click(SUBMIT);
    }
}
