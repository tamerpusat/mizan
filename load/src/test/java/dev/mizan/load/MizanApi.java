package dev.mizan.load;

import static io.gatling.javaapi.core.CoreDsl.StringBody;
import static io.gatling.javaapi.core.CoreDsl.jsonPath;
import static io.gatling.javaapi.http.HttpDsl.http;
import static io.gatling.javaapi.http.HttpDsl.status;

import io.gatling.javaapi.http.HttpProtocolBuilder;
import io.gatling.javaapi.http.HttpRequestActionBuilder;
import java.time.Duration;

/** The requests. Where they need a token, a wallet or a payment, they take the one in the session. */
final class MizanApi {
    /** How long the application asks those to wait whom it turns away. */
    static final Duration RETRY_AFTER = Duration.ofSeconds(1);

    private MizanApi() {}

    static HttpProtocolBuilder at(String url) {
        return http.baseUrl(url)
                .acceptHeader("application/json")
                .contentTypeHeader("application/json")
                // Real customers would come through a load balancer, which keeps its connections open.
                .shareConnections()
                // Otherwise Gatling says hello to its own website first.
                .disableWarmUp();
    }

    /** Does not count, because it is no failure of the application that it takes a moment to start. */
    static HttpRequestActionBuilder ready() {
        return http("Ready")
                .get("/health/services")
                .check(status().is(200).saveAs("ready"))
                .silent();
    }

    static HttpRequestActionBuilder register() {
        return http("Register")
                .post("/api/v1/auth/register")
                .body(StringBody("""
                        {"email": "#{email}", "fullName": "Load Test", "password": "a password for tests"}"""))
                .check(status().is(201));
    }

    static HttpRequestActionBuilder signInAsOperator() {
        return http("Sign in as operator")
                .post("/api/v1/auth/login")
                .body(StringBody("""
                        {"email": "operator@mizan.local", "password": "operator-password"}"""))
                .check(status().is(200));
    }

    static HttpRequestActionBuilder openWallet() {
        return post("Open a wallet", "/api/v1/wallets", """
                {"currency": "TRY"}""");
    }

    /** The service for the banks hears about a new wallet a moment later than its owner, and until then answers with 404. */
    static HttpRequestActionBuilder startToAddMoney(int amount) {
        return http("Add money")
                .post("/api/v1/top-ups")
                .header("Authorization", "Bearer #{token}")
                .body(StringBody("""
                        {"walletId": "#{walletId}", "amount": %d}""".formatted(amount)))
                .check(
                        status().in(201, 404),
                        jsonPath("$.paymentPage").optional().saveAs("paymentPage"));
    }

    /** Clicks on "pay", as far as the bank can tell. */
    static HttpRequestActionBuilder payAtBank() {
        return http("Pay at the bank")
                .post("#{paymentPage}")
                // It is an address already, with a signature that would not fit any more if something was changed.
                .disableUrlEncoding()
                .asFormUrlEncoded()
                .formParam("decision", "pay")
                .disableFollowRedirect()
                .check(status().is(302));
    }

    static HttpRequestActionBuilder pay(String name) {
        return post(name, "/api/v1/transfers", """
                {
                  "sourceWalletId": "#{payment.sender.walletId}",
                  "destinationWalletNumber": "#{payment.recipient.walletNumber}",
                  "amount": #{payment.amount}
                }""").header("Idempotency-Key", "#{payment.idempotencyKey}");
    }

    static HttpRequestActionBuilder wallets(String name) {
        return get(name, "/api/v1/wallets");
    }

    static HttpRequestActionBuilder statement() {
        return get("Statement", "/api/v1/wallets/#{walletId}/statement");
    }

    static HttpRequestActionBuilder notifications() {
        return get("Notifications", "/api/v1/notifications");
    }

    static HttpRequestActionBuilder trialBalance() {
        return get("Trial balance", "/api/v1/operations/trial-balance");
    }

    private static HttpRequestActionBuilder post(String name, String path, String json) {
        return http(name)
                .post(path)
                .header("Authorization", "Bearer #{token}")
                .body(StringBody(json))
                .check(status().is(201));
    }

    private static HttpRequestActionBuilder get(String name, String path) {
        return http(name).get(path).header("Authorization", "Bearer #{token}").check(status().is(200));
    }
}
