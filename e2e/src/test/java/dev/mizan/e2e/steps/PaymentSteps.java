package dev.mizan.e2e.steps;

import dev.mizan.e2e.api.MizanApi;
import dev.mizan.e2e.cast.Person;
import dev.mizan.e2e.pages.WalletsPage;
import dev.mizan.e2e.text.Money;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.When;
import lombok.RequiredArgsConstructor;

@RequiredArgsConstructor
public final class PaymentSteps {
    private static final String PAYMENTS = "/api/v1/transfers";

    private final MizanApi api;

    @Given("{person} has sent {money} to {person} for {string}")
    public void hasSent(Person sender, Money money, Person recipient, String description) {
        var from = sender.wallet(money.currency());
        var to = recipient.wallet(money.currency());
        api.transfer(sender.account(), from, to, money, description);
    }

    @Given("{person} has tried in vain to send {money} to {person}")
    public void hasTriedToSend(Person sender, Money money, Person recipient) {
        var from = sender.wallet(money.currency());
        api.transferInVain(sender.account(), from, recipient.wallet(money.currency()), money);
    }

    @Given("the answer to the next payment of {person} gets lost")
    public void answerGetsLost(Person person) {
        person.browser().loseNextAnswerFrom(PAYMENTS);
    }

    @Given("the server is too busy for the next {int} attempts of {person} to pay")
    public void serverIsTooBusy(int attempts, Person person) {
        person.browser().turnAwayNextRequestsTo(PAYMENTS, attempts);
    }

    @When("{person} sends {money} to {person} for {string}")
    public void sends(Person sender, Money money, Person recipient, String description) {
        fillIn(sender, money, numberOf(recipient, money.currency()), description)
                .pay();
    }

    @When("{person} sends {money} to {person} for {string} with a double click")
    public void sendsWithDoubleClick(Person sender, Money money, Person recipient, String description) {
        fillIn(sender, money, numberOf(recipient, money.currency()), description)
                .payWithDoubleClick();
    }

    @When("{person} sends {money} to the {currency} wallet of {person}")
    public void sendsToWallet(Person sender, Money money, String currency, Person recipient) {
        fillIn(sender, money, numberOf(recipient, currency), "").pay();
    }

    @When("{person} sends {money} to the wallet number {string}")
    public void sendsToNumber(Person sender, Money money, String walletNumber) {
        fillIn(sender, money, walletNumber, "").pay();
    }

    @When("{person} sends the same payment again")
    @When("{person} impatiently clicks once more")
    public void sendsAgain(Person sender) {
        sender.walletsPage().pay();
    }

    private static String numberOf(Person owner, String currency) {
        return owner.wallet(currency).number();
    }

    private static WalletsPage fillIn(Person sender, Money money, String walletNumber, String description) {
        var page = sender.walletsPage().select(money.currency());
        page.fillInPayment(walletNumber, money.amount().toPlainString(), description);
        return page;
    }
}
