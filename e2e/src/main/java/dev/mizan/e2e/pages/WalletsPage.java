package dev.mizan.e2e.pages;

import static dev.mizan.e2e.browser.Ui.testId;

import dev.mizan.e2e.browser.Ui;
import dev.mizan.e2e.text.Amounts;
import dev.mizan.e2e.text.Money;
import java.util.List;
import lombok.RequiredArgsConstructor;
import org.openqa.selenium.By;

/** The screen of a customer: their wallets as tabs, everything about the selected one, and the latest news. */
@RequiredArgsConstructor
public final class WalletsPage {
    private static final By NEW_CURRENCY = testId("open-currency");
    private static final By CURRENCIES = By.cssSelector("[data-testid='open-currency'] option");
    private static final By OPEN_WALLET = testId("open-submit");
    private static final By BALANCE = testId("balance");
    private static final By DEPOSIT_AMOUNT = testId("deposit-amount");
    private static final By DEPOSIT = testId("deposit-submit");
    private static final By RECIPIENT = testId("send-to");
    private static final By AMOUNT = testId("send-amount");
    private static final By DESCRIPTION = testId("send-description");
    private static final By SEND = testId("send-submit");
    private static final By IBAN = testId("withdraw-iban");
    private static final By WITHDRAWAL_AMOUNT = testId("withdraw-amount");
    private static final By WITHDRAW = testId("withdraw-submit");
    private static final By STATEMENT_LINES = testId("statement-line");
    private static final By OLDER_LINES = testId("load-older");
    private static final By NOTIFICATIONS = By.cssSelector("[data-testid='notification'] span");

    private final Ui ui;

    /** The currencies in which another wallet can be opened right now. */
    public List<String> currenciesOnOffer() {
        return ui.readAll(CURRENCIES, currency -> currency.attribute("value"));
    }

    public void open(String currency) {
        ui.choose(NEW_CURRENCY, currency);
        ui.click(OPEN_WALLET);
    }

    /** Makes sure that this wallet is the selected one. */
    public WalletsPage select(String currency) {
        var tab = "//button[@data-testid='wallet-tab'][span='%s']".formatted(currency);
        var selectedTab = By.xpath(tab + "[@aria-pressed='true']");
        if (!ui.shows(selectedTab)) {
            ui.click(By.xpath(tab));
            ui.textOf(selectedTab);
        }
        return this;
    }

    public Money balance() {
        return Money.parse(ui.textOf(BALANCE));
    }

    /** Leads to the payment page of the bank, unless there is something wrong with the amount. */
    public void deposit(String amount) {
        bringToFront("deposit");
        ui.type(DEPOSIT_AMOUNT, amount);
        ui.click(DEPOSIT);
    }

    public void withdraw(String amount, String iban) {
        bringToFront("withdraw");
        ui.type(IBAN, iban);
        ui.type(WITHDRAWAL_AMOUNT, amount);
        ui.click(WITHDRAW);
    }

    public void fillInPayment(String recipient, String amount, String description) {
        bringToFront("send");
        ui.type(RECIPIENT, recipient);
        ui.type(AMOUNT, amount);
        ui.type(DESCRIPTION, description);
    }

    public void pay() {
        ui.click(SEND);
    }

    public void payWithDoubleClick() {
        ui.doubleClick(SEND);
    }

    /** The entries that are on the screen right now, newest first. */
    public List<StatementLine> statement() {
        return ui.readAll(
                STATEMENT_LINES,
                line -> new StatementLine(
                        line.text(testId("line-title")),
                        line.text(testId("line-description")),
                        Amounts.parse(line.text(testId("line-amount"))),
                        line.text(testId("withdrawal-progress"))));
    }

    public boolean hasOlderEntries() {
        return ui.shows(OLDER_LINES);
    }

    public void loadOlderEntries() {
        ui.click(OLDER_LINES);
    }

    /** The news that is on the screen right now, newest first. */
    public List<String> notifications() {
        return ui.textsOf(NOTIFICATIONS);
    }

    /** The forms lie on top of each other like index cards, and the tab of each of them sticks out. */
    private void bringToFront(String slip) {
        ui.click(testId("slip-" + slip));
    }
}
