package dev.mizan.e2e.pages;

import static dev.mizan.e2e.browser.Ui.testId;

import dev.mizan.e2e.browser.Ui;
import java.util.List;
import lombok.RequiredArgsConstructor;
import org.openqa.selenium.By;

/** The screen of the operator: the proof that the books balance, and the tools to put a mistake right. */
@RequiredArgsConstructor
public final class OperationsPage {
    private static final By VERDICT = testId("stamp");
    private static final By TRANSACTIONS = testId("transaction");
    private static final By DESCRIPTION = testId("transaction-description");

    private final Ui ui;

    /** What the stamp under the trial balance says. */
    public String verdict() {
        return ui.textOf(VERDICT);
    }

    public void lookUp(String walletNumber) {
        ui.type(testId("lookup-number"), walletNumber);
        ui.click(testId("lookup-submit"));
    }

    /** The descriptions of the transactions that are on the screen right now, newest first. */
    public List<String> transactions() {
        return ui.readAll(TRANSACTIONS, row -> row.text(DESCRIPTION));
    }

    public boolean isReversed(String description) {
        return ui.readAll(
                        TRANSACTIONS,
                        row -> row.text(DESCRIPTION).equals(description) && row.has(testId("is-reversed")))
                .contains(true);
    }

    /** Asks for the reversal of the transaction with this description, which opens a dialog. */
    public void startReversal(String description) {
        ui.clickInside(TRANSACTIONS, row -> row.text(DESCRIPTION).equals(description), testId("reverse"));
    }

    public void confirmReversal(String reason) {
        ui.type(testId("reversal-reason"), reason);
        ui.click(testId("reversal-submit"));
    }

    public void freeze(String walletNumber) {
        ui.type(testId("freeze-number"), walletNumber);
        ui.click(testId("freeze-submit"));
    }

    public void unfreeze(String walletNumber) {
        ui.type(testId("freeze-number"), walletNumber);
        ui.click(testId("unfreeze-submit"));
    }
}
