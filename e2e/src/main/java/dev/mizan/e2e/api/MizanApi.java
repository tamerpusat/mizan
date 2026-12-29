package dev.mizan.e2e.api;

import static io.restassured.RestAssured.given;

import com.fasterxml.jackson.annotation.JsonIgnoreProperties;
import dev.mizan.e2e.config.Settings;
import dev.mizan.e2e.text.Language;
import dev.mizan.e2e.text.Money;
import dev.mizan.e2e.text.Texts;
import io.qameta.allure.restassured.AllureRestAssured;
import io.restassured.builder.RequestSpecBuilder;
import io.restassured.common.mapper.TypeRef;
import io.restassured.http.ContentType;
import io.restassured.response.Response;
import io.restassured.response.ValidatableResponse;
import io.restassured.specification.RequestSpecification;
import java.math.BigDecimal;
import java.util.EnumMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.UUID;
import lombok.Getter;

/**
 * Prepares what a scenario starts from, through the same API that the site uses. That is much faster than
 * clicking, and a scenario about payments cannot fail because of the registration form.
 */
public final class MizanApi {
    private final RequestSpecification anonymous;

    /** The number under which the monitoring knows what the latest request has caused. */
    @Getter
    private String latestTrace;

    public MizanApi(Settings settings) {
        anonymous = new RequestSpecBuilder()
                .setBaseUri(settings.apiUrl())
                .setContentType(ContentType.JSON)
                .build();
    }

    /** Whether the application has started and can reach its database. */
    public boolean isReady() {
        return given(anonymous).get("/health/services").statusCode() == 200;
    }

    public Account register(String fullName, String email, String password) {
        return enter("/auth/register", Map.of("fullName", fullName, "email", email, "password", password), 201);
    }

    public Account signIn(String email, String password) {
        return enter("/auth/login", Map.of("email", email, "password", password), 200);
    }

    public Wallet openWallet(Account owner, String currency) {
        return post(owner, "/wallets", Map.of("currency", currency), 201)
                .extract()
                .as(Wallet.class);
    }

    /**
     * Starts to add money.
     *
     * @return where to pay. Nothing if the wallet is so new that not every service has heard of it
     */
    public Optional<String> startTopUp(Account owner, Wallet wallet, Money money) {
        var response = send(owner, "/top-ups", Map.of("walletId", wallet.id(), "amount", money.amount()));
        return response.statusCode() == 404
                ? Optional.empty()
                : Optional.of(response.then()
                        .statusCode(201)
                        .extract()
                        .as(StartedTopUp.class)
                        .paymentPage());
    }

    /**
     * Clicks on "pay", as far as the bank can tell.
     *
     * @param habit what the bank does with the payment, by the name that the test bank has for it
     */
    public void payAtBank(String paymentPage, String habit) {
        given(anonymous)
                .filter(new AllureRestAssured())
                .contentType(ContentType.URLENC)
                // It is an address already, with a signature that would not fit any more if something was changed.
                .urlEncodingEnabled(false)
                .redirects()
                .follow(false)
                .formParam("decision", "pay")
                .formParam("habit", habit)
                .post(paymentPage)
                .then()
                .statusCode(302);
    }

    /** Is asked again and again while something is on its way, so it is not shown in the report. */
    public BigDecimal balance(Account owner, Wallet wallet) {
        return given(anonymous)
                .auth()
                .oauth2(owner.accessToken())
                .get("/api/v1/wallets")
                .then()
                .statusCode(200)
                .extract()
                .as(new TypeRef<List<WalletBalance>>() {})
                .stream()
                .filter(balance -> balance.id().equals(wallet.id()))
                .map(balance -> balance.balance().setScale(2))
                .findFirst()
                .orElseThrow();
    }

    public void withdraw(Account owner, Wallet wallet, Money money, String iban) {
        post(owner, "/wallets/" + wallet.id() + "/withdrawals", Map.of("amount", money.amount(), "iban", iban), 201);
    }

    public void transfer(Account sender, Wallet from, Wallet to, Money money, String description) {
        var transfer = Map.of(
                "sourceWalletId", from.id(),
                "destinationWalletNumber", to.number(),
                "amount", money.amount(),
                "description", description);
        post(sender, "/transfers", transfer, 201);
    }

    /** Tries it with more money than there is. */
    public void transferInVain(Account sender, Wallet from, Wallet to, Money money) {
        var transfer =
                Map.of("sourceWalletId", from.id(), "destinationWalletNumber", to.number(), "amount", money.amount());
        post(sender, "/transfers", transfer, 422);
    }

    public void freeze(Account operator, Wallet wallet) {
        post(operator, "/operations/wallets/" + wallet.number() + "/freeze", Map.of(), 204);
    }

    /** Everything that the interface can say. */
    public Texts texts() {
        var dictionaries = new EnumMap<Language, Map<String, String>>(Language.class);
        for (var language : Language.values()) {
            dictionaries.put(
                    language,
                    given(anonymous)
                            .get("/i18n/" + language.code() + ".json")
                            .then()
                            .statusCode(200)
                            .extract()
                            .as(new TypeRef<Map<String, String>>() {}));
        }
        return new Texts(dictionaries);
    }

    /** These requests are not shown in the report, because they contain a password and an access token. */
    private Account enter(String path, Map<String, String> credentials, int expectedStatus) {
        var session = given(anonymous)
                .body(credentials)
                .post("/api/v1" + path)
                .then()
                .statusCode(expectedStatus)
                .extract();
        return new Account(session.as(SignedInUser.class).accessToken(), session.asString());
    }

    private ValidatableResponse post(Account account, String path, Object body, int expectedStatus) {
        return send(account, path, body).then().statusCode(expectedStatus);
    }

    private Response send(Account account, String path, Object body) {
        latestTrace = UUID.randomUUID().toString().replace("-", "");
        return given(anonymous)
                .filter(new AllureRestAssured())
                .auth()
                .oauth2(account.accessToken())
                .header("Idempotency-Key", UUID.randomUUID().toString())
                .header("traceparent", "00-%s-%s-01".formatted(latestTrace, latestTrace.substring(16)))
                .body(body)
                .post("/api/v1" + path);
    }

    @JsonIgnoreProperties(ignoreUnknown = true)
    private record SignedInUser(String accessToken) {}

    @JsonIgnoreProperties(ignoreUnknown = true)
    private record StartedTopUp(String paymentPage) {}

    @JsonIgnoreProperties(ignoreUnknown = true)
    private record WalletBalance(String id, BigDecimal balance) {}
}
