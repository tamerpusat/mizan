package dev.mizan.e2e.pages;

import static dev.mizan.e2e.browser.Ui.testId;

import dev.mizan.e2e.browser.Ui;
import java.util.List;
import java.util.Optional;
import lombok.RequiredArgsConstructor;
import org.openqa.selenium.By;

/** The screen of the operator: the proof that the books balance, and the tools to put a mistake right. */
@RequiredArgsConstructor
public final class OperationsPage {
    private static final By VERDICT = testId("stamp");
    private static final By TRANSACTIONS = testId("transaction");
    private static final By DESCRIPTION = testId("transaction-description");
    private static final By PROGRESS = testId("withdrawal-progress");
    private static final By CASES = testId("case");
    private static final By WALLET_NUMBER = testId("case-wallet");
    private static final By REASON = testId("case-reason");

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

    /** What a bank has made of the withdrawals that are on the screen right now, newest first. */
    public List<String> progressOfWithdrawals() {
        return ui.textsOf(PROGRESS);
    }

    /** Asks for the reversal of the transaction with this description, which opens a dialog. */
    public void startReversal(String description) {
        ui.clickInside(TRANSACTIONS, row -> row.text(DESCRIPTION).equals(description), testId("reverse"));
    }

    public void confirmReversal(String reason) {
        ui.type(testId("reversal-reason"), reason);
        ui.click(testId("reversal-submit"));
    }

    /** Why this wallet is suspicious right now. It has one reason at most. */
    public List<String> suspicionsAbout(String walletNumber) {
        return ui
                .readAll(
                        CASES,
                        row -> isAbout(row, walletNumber) ? Optional.of(row.text(REASON)) : Optional.<String>empty())
                .stream()
                .flatMap(Optional::stream)
                .toList();
    }

    public void confirmSuspicionAbout(String walletNumber) {
        ui.clickInside(CASES, row -> isAbout(row, walletNumber), testId("confirm-case"));
    }

    public void dismissSuspicionAbout(String walletNumber) {
        ui.clickInside(CASES, row -> isAbout(row, walletNumber), testId("dismiss-case"));
    }

    public void freeze(String walletNumber) {
        ui.type(testId("freeze-number"), walletNumber);
        ui.click(testId("freeze-submit"));
    }

    public void unfreeze(String walletNumber) {
        ui.type(testId("freeze-number"), walletNumber);
        ui.click(testId("unfreeze-submit"));
    }

    /** On the screen, the number is in groups of four. */
    private static boolean isAbout(Ui.Item row, String walletNumber) {
        return row.text(WALLET_NUMBER).replace(" ", "").equals(walletNumber);
    }
}
