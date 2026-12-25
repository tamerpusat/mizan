package dev.mizan.e2e.pages;

import static dev.mizan.e2e.browser.Ui.testId;

import dev.mizan.e2e.browser.Ui;
import dev.mizan.e2e.text.Money;
import lombok.RequiredArgsConstructor;
import org.openqa.selenium.By;

/** The page of the bank on which customers pay. It belongs to the bank and not to the site. */
@RequiredArgsConstructor
public final class PaymentPage {
    private static final By AMOUNT = testId("payment-amount");
    private static final By HABIT = testId("payment-habit");
    private static final By PAY = testId("payment-pay");
    private static final By CANCEL = testId("payment-cancel");

    private final Ui ui;

    public Money amount() {
        return Money.parse(ui.textOf(AMOUNT));
    }

    /** @param habit what the bank does with the payment, by the name that the test bank has for it */
    public void pay(String habit) {
        ui.choose(HABIT, habit);
        ui.click(PAY);
    }

    public void cancel() {
        ui.click(CANCEL);
    }
}
