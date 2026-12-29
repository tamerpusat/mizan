package dev.mizan.e2e.pages;

import static dev.mizan.e2e.browser.Ui.testId;

import dev.mizan.e2e.browser.Ui;
import java.util.List;
import java.util.Optional;
import java.util.function.Function;
import lombok.RequiredArgsConstructor;
import org.openqa.selenium.By;

/** The part of the back office that shows whether the bank says the same as the ledger. */
@RequiredArgsConstructor
public final class ReconciliationPanel {
    private static final By VERDICT = testId("bank-stamp");
    private static final By DIFFERENCES = testId("bank-difference");
    private static final By WALLET_NUMBER = testId("difference-wallet");
    private static final By MEANING = testId("difference-meaning");
    private static final By NOTE = testId("difference-note");

    private final Ui ui;

    /** What the stamp under the books of the bank says. */
    public String verdict() {
        return ui.textOf(VERDICT);
    }

    public void askBank() {
        ui.click(testId("ask-bank"));
    }

    /** What is different about the money in this wallet, as far as it is on the screen right now. */
    public List<String> differencesAbout(String walletNumber) {
        return read(walletNumber, MEANING);
    }

    /** What somebody has found out about that. */
    public List<String> explanationsAbout(String walletNumber) {
        return read(walletNumber, NOTE);
    }

    public void takeBackFrom(String walletNumber, String reason) {
        ui.clickInside(DIFFERENCES, row -> isAbout(row, walletNumber), testId("take-back"));
        ui.type(testId("taking-back-reason"), reason);
        ui.click(testId("taking-back-submit"));
    }

    public void explainDifferenceAbout(String walletNumber, String note) {
        ui.clickInside(DIFFERENCES, row -> isAbout(row, walletNumber), testId("explain"));
        ui.type(testId("explanation-reason"), note);
        ui.click(testId("explanation-submit"));
    }

    private List<String> read(String walletNumber, By part) {
        Function<Ui.Item, Optional<String>> reader =
                row -> isAbout(row, walletNumber) && row.has(part) ? Optional.of(row.text(part)) : Optional.empty();
        return ui.readAll(DIFFERENCES, reader).stream()
                .flatMap(Optional::stream)
                .toList();
    }

    /** On the screen, the number is in groups of four. */
    private static boolean isAbout(Ui.Item row, String walletNumber) {
        return row.text(WALLET_NUMBER).replace(" ", "").equals(walletNumber);
    }
}
