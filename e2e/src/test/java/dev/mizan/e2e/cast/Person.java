package dev.mizan.e2e.cast;

import dev.mizan.e2e.api.Account;
import dev.mizan.e2e.api.MizanApi;
import dev.mizan.e2e.api.Wallet;
import dev.mizan.e2e.browser.Browser;
import dev.mizan.e2e.browser.Device;
import dev.mizan.e2e.config.Settings;
import dev.mizan.e2e.pages.OperationsPage;
import dev.mizan.e2e.pages.PaymentPage;
import dev.mizan.e2e.pages.ReconciliationPanel;
import dev.mizan.e2e.pages.Screen;
import dev.mizan.e2e.pages.SignInPage;
import dev.mizan.e2e.pages.WalletsPage;
import dev.mizan.e2e.text.Money;
import java.math.BigDecimal;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.function.Consumer;
import java.util.function.Supplier;
import lombok.AccessLevel;
import lombok.Getter;
import lombok.RequiredArgsConstructor;
import lombok.Setter;
import org.awaitility.Awaitility;

/**
 * Someone in a scenario. Their account, wallets and browser come into being when a step first needs them, so
 * a scenario only pays for what it uses.
 */
@RequiredArgsConstructor(access = AccessLevel.PACKAGE)
public final class Person implements AutoCloseable {
    private final Settings settings;
    private final MizanApi api;

    @Getter
    private final String name;

    @Getter
    private final String email;

    @Getter
    private final String password;

    /** How this person gets into the system without a browser. */
    private final Supplier<Account> entrance;

    private final Map<String, Wallet> wallets = new HashMap<>();
    private final List<Consumer<Browser>> preparations = new ArrayList<>();
    private Account account;
    private Browser browser;

    @Setter
    private Device device = Device.DESKTOP;

    /** Where this person wants to have money paid out. */
    @Getter
    @Setter
    private BankAccount bankAccount = BankAccount.GOOD;

    public Account account() {
        if (account == null) {
            account = entrance.get();
        }
        return account;
    }

    public Wallet wallet(String currency) {
        return wallets.computeIfAbsent(currency, missing -> api.openWallet(account(), missing));
    }

    /**
     * Pays at the bank, without a browser. The bank has to be told about a new wallet, and tells when the money has
     * arrived. Both take a moment.
     */
    public void addMoney(Money money, int times) {
        var wallet = wallet(money.currency());
        var expected = api.balance(account(), wallet).add(money.amount().multiply(BigDecimal.valueOf(times)));

        for (var i = 0; i < times; i++) {
            Awaitility.await("The bank should have heard of the wallet")
                    .until(() -> api.startTopUp(account(), wallet, money), Optional::isPresent)
                    .ifPresent(paymentPage -> api.payAtBank(paymentPage, bankAccount.code()));
        }
        Awaitility.await("The money should have arrived").until(() -> api.balance(account(), wallet), expected::equals);
    }

    /** Does something with the browser of this person that has to be done before the first request. */
    public void prepareBrowser(Consumer<Browser> preparation) {
        if (browser != null) {
            throw new IllegalStateException("It is too late, " + name + " has already opened the site.");
        }
        preparations.add(preparation);
    }

    /** The browser of this person. It opens the site signed in, unless an earlier step came another way. */
    public Browser browser() {
        if (browser == null) {
            var session = account().session();
            var started = newBrowser();
            preparations.forEach(preparation -> preparation.accept(started));
            started.visitSignedIn(session, settings.language());
        }
        return browser;
    }

    /** Opens the browser without the site, for the steps in which arriving is what matters. */
    public Browser newBrowser() {
        close();
        browser = Browser.start(settings, device);
        return browser;
    }

    public Optional<Browser> openBrowser() {
        return Optional.ofNullable(browser);
    }

    /** The door of the site, where this person arrives if they are not there yet. */
    public SignInPage signInPage() {
        if (browser == null) {
            newBrowser().visit(settings.language());
        }
        return new SignInPage(browser.ui());
    }

    public WalletsPage walletsPage() {
        return new WalletsPage(browser().ui());
    }

    public PaymentPage paymentPage() {
        return new PaymentPage(browser().ui());
    }

    public OperationsPage operationsPage() {
        return new OperationsPage(browser().ui());
    }

    public ReconciliationPanel reconciliationPanel() {
        return new ReconciliationPanel(browser().ui());
    }

    public Screen screen() {
        return new Screen(browser().ui());
    }

    @Override
    public void close() {
        if (browser != null) {
            browser.close();
            browser = null;
        }
    }
}
