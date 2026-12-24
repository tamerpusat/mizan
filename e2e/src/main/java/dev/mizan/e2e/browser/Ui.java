package dev.mizan.e2e.browser;

import java.time.Duration;
import java.util.List;
import java.util.function.Consumer;
import java.util.function.Function;
import java.util.function.Predicate;
import java.util.function.Supplier;
import lombok.RequiredArgsConstructor;
import org.openqa.selenium.By;
import org.openqa.selenium.InvalidElementStateException;
import org.openqa.selenium.NoSuchElementException;
import org.openqa.selenium.StaleElementReferenceException;
import org.openqa.selenium.WebDriver;
import org.openqa.selenium.WebElement;
import org.openqa.selenium.interactions.Actions;
import org.openqa.selenium.support.ui.FluentWait;
import org.openqa.selenium.support.ui.Select;

/**
 * Reads and operates the elements of a page. This is the only class that waits: pages say what they want
 * and get it as soon as it is there, so no page has to think about timing and no test needs a sleep.
 */
@RequiredArgsConstructor
public final class Ui {
    private static final Duration POLL_INTERVAL = Duration.ofMillis(50);

    /** What happens while a page is still changing: something is missing, was just replaced, or is covered. */
    private static final List<Class<? extends Throwable>> SIGNS_OF_CHANGE = List.of(
            NoSuchElementException.class, StaleElementReferenceException.class, InvalidElementStateException.class);

    private final WebDriver driver;
    private final Duration patience;

    /** Finds elements by the attribute that exists for the tests, so that a redesign does not break them. */
    public static By testId(String id) {
        return By.cssSelector("[data-testid='" + id + "']");
    }

    public void click(By target) {
        perform(target, WebElement::click);
    }

    public void doubleClick(By target) {
        perform(
                target,
                element -> new Actions(driver)
                        .scrollToElement(element)
                        .doubleClick(element)
                        .perform());
    }

    public void type(By field, String text) {
        perform(field, input -> {
            input.clear();
            input.sendKeys(text);
        });
    }

    public void choose(By list, String value) {
        perform(list, element -> new Select(element).selectByValue(value));
    }

    /** The text of an element, once it has one. */
    public String textOf(By target) {
        return patiently(() -> {
            var text = visible(target).getText();
            return text.isBlank() ? null : text;
        });
    }

    /** Whether this is on the screen right now. */
    public boolean shows(By target) {
        return !textsOf(target).isEmpty();
    }

    /** The texts of everything that is visible right now. None is an answer too, so this does not wait. */
    public List<String> textsOf(By targets) {
        return readAll(targets, Item::text);
    }

    /** Reads every visible item of a list or a table as it is right now. */
    public <T> List<T> readAll(By items, Function<Item, T> reader) {
        return patiently(() -> driver.findElements(items).stream()
                .filter(WebElement::isDisplayed)
                .map(element -> reader.apply(new Item(element)))
                .toList());
    }

    /** Clicks something inside the first item that fits. */
    public void clickInside(By items, Predicate<Item> fits, By target) {
        patiently(() -> {
            driver.findElements(items).stream()
                    .filter(element -> fits.test(new Item(element)))
                    .findFirst()
                    .orElseThrow(() -> new NoSuchElementException("No item fits, of " + items))
                    .findElement(target)
                    .click();
            return true;
        });
    }

    private void perform(By target, Consumer<WebElement> action) {
        patiently(() -> {
            action.accept(visible(target));
            return true;
        });
    }

    private WebElement visible(By target) {
        return driver.findElements(target).stream()
                .filter(WebElement::isDisplayed)
                .findFirst()
                .orElseThrow(() -> new NoSuchElementException("Nothing visible fits " + target));
    }

    private <T> T patiently(Supplier<T> attempt) {
        return new FluentWait<>(driver)
                .withTimeout(patience)
                .pollingEvery(POLL_INTERVAL)
                .ignoreAll(SIGNS_OF_CHANGE)
                .until(ignored -> attempt.get());
    }

    /** One entry of a list, or one row of a table. */
    @RequiredArgsConstructor
    public static final class Item {
        private final WebElement element;

        public String text() {
            return element.getText();
        }

        /** The text of a part, or nothing if the item does not have that part. */
        public String text(By part) {
            return element.findElements(part).stream()
                    .map(WebElement::getText)
                    .findFirst()
                    .orElse("");
        }

        public String attribute(String name) {
            return element.getDomAttribute(name);
        }

        public boolean has(By part) {
            return !element.findElements(part).isEmpty();
        }
    }
}
