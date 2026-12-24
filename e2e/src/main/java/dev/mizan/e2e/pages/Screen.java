package dev.mizan.e2e.pages;

import static dev.mizan.e2e.browser.Ui.testId;

import dev.mizan.e2e.browser.Ui;
import dev.mizan.e2e.text.Language;
import java.util.List;
import lombok.RequiredArgsConstructor;
import org.openqa.selenium.By;

/** What all screens have in common: a heading, a way to change the language, and messages for the user. */
@RequiredArgsConstructor
public final class Screen {
    private static final By EVERYTHING = By.id("app");
    private static final By HEADING = By.tagName("h1");
    private static final By MESSAGES = By.cssSelector(".field-error, .form-message, .notice");

    private final Ui ui;

    /** Everything that can be read on the screen. */
    public String text() {
        return ui.textOf(EVERYTHING);
    }

    public String heading() {
        return ui.textOf(HEADING);
    }

    public String currentUser() {
        return ui.textOf(testId("current-user"));
    }

    public void signOut() {
        ui.click(testId("sign-out"));
    }

    public void switchTo(Language language) {
        ui.click(testId("language-" + language.code()));
    }

    /** The messages that are on the screen right now: good news, refusals and warnings. */
    public List<String> messages() {
        return ui.textsOf(MESSAGES);
    }

    /**
     * The messages about one field that are on the screen right now. The field is found by its label, and the
     * message by its link to the field, which is how a screen reader finds them.
     */
    public List<String> messagesAbout(String label) {
        var field = "//input[@id = //label[. = \"%s\"]/@for]".formatted(label);
        return ui.textsOf(By.xpath("//*[@id = %s/@aria-describedby]".formatted(field)));
    }
}
