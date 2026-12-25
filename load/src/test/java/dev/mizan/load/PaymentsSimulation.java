package dev.mizan.load;

import static io.gatling.javaapi.core.CoreDsl.asLongAsDuring;
import static io.gatling.javaapi.core.CoreDsl.atOnceUsers;
import static io.gatling.javaapi.core.CoreDsl.crashLoadGeneratorIf;
import static io.gatling.javaapi.core.CoreDsl.doIf;
import static io.gatling.javaapi.core.CoreDsl.exec;
import static io.gatling.javaapi.core.CoreDsl.jsonPath;
import static io.gatling.javaapi.core.CoreDsl.pause;
import static io.gatling.javaapi.core.CoreDsl.percent;
import static io.gatling.javaapi.core.CoreDsl.randomSwitch;
import static io.gatling.javaapi.core.CoreDsl.scenario;
import static io.gatling.javaapi.core.CoreDsl.slo;
import static io.gatling.javaapi.core.CoreDsl.tryMax;

import io.gatling.javaapi.core.ScenarioBuilder;
import io.gatling.javaapi.core.Session;
import io.gatling.javaapi.core.Simulation;
import java.time.Duration;
import java.util.List;
import java.util.UUID;
import java.util.concurrent.CopyOnWriteArrayList;
import java.util.concurrent.ThreadLocalRandom;

/**
 * Many customers pay each other at the same time. Being fast is only half of it: when they are done, every
 * single balance has to be right.
 */
public final class PaymentsSimulation extends Simulation {
    private static final String APP_URL = System.getProperty("app.url", "http://localhost:8080");
    private static final Load LOAD = Load.of(System.getProperty("load", "steady"));
    private static final int PAYMENTS_PER_SECOND = Integer.getInteger("payments", 100);
    private static final Duration TIME = Duration.ofSeconds(Integer.getInteger("seconds", 60));
    private static final int CUSTOMERS = Integer.getInteger("customers", 200);

    private static final int OPENING_AT_ONCE = 4;
    private static final int FIRST_BALANCE = 10_000;
    private static final int AMOUNT = 1;
    private static final int LAST_AMOUNT = 2;
    private static final Duration PATIENCE = Duration.ofSeconds(Integer.getInteger("patience", 5));
    private static final Duration A_MOMENT = Duration.ofMillis(100);

    private static final String PAY = "Pay";
    private static final String CATCH_UP = "Catch up";

    private final List<Customer> customers = new CopyOnWriteArrayList<>();

    /** Containers take a moment to start. If they do not, one clear message is better than many failures. */
    private final ScenarioBuilder gettingReady = scenario("The application gets ready")
            .exec(asLongAsDuring(session -> !session.contains("ready"), Duration.ofMinutes(1))
                    .on(pause(Duration.ofSeconds(1)).exec(MizanApi.ready())))
            .exec(crashLoadGeneratorIf(
                    "The application at %s has to be running.".formatted(APP_URL),
                    session -> !session.contains("ready")));

    /** Only a few at once: a password is slow to hash, by design, and that is not what is measured here. */
    private final ScenarioBuilder opening = scenario("Customers open accounts")
            .repeat(session -> CUSTOMERS / OPENING_AT_ONCE)
            .on(exec(session -> session.set("email", UUID.randomUUID() + "@load.test"))
                    .exec(MizanApi.register().check(jsonPath("$.accessToken").saveAs("token")))
                    .exec(MizanApi.openWallet()
                            .check(
                                    jsonPath("$.id").saveAs("walletId"),
                                    jsonPath("$.number").saveAs("walletNumber")))
                    .exec(session -> session.remove("paymentPage").set("balance", 0))
                    .exec(asLongAsDuring(session -> !session.contains("paymentPage"), PATIENCE)
                            .on(pause(A_MOMENT).exec(MizanApi.startToAddMoney(FIRST_BALANCE))))
                    .exec(MizanApi.payAtBank())
                    .exec(asLongAsDuring(session -> session.getInt("balance") < FIRST_BALANCE, PATIENCE)
                            .on(pause(A_MOMENT)
                                    .exec(MizanApi.wallets("Has the money arrived?")
                                            .check(jsonPath("$[0].balance")
                                                    .ofInt()
                                                    .saveAs("balance")))))
                    .exec(session -> session.getInt("balance") < FIRST_BALANCE ? session.markAsFailed() : session)
                    .exitHereIfFailed()
                    .exec(session -> {
                        customers.add(new Customer(
                                session.getString("token"),
                                session.getString("walletId"),
                                session.getString("walletNumber"),
                                FIRST_BALANCE));
                        return session;
                    }));

    /** Whoever is turned away tries again with the same key, and one in twenty does so for no reason. */
    private final ScenarioBuilder paying = scenario("Customers pay each other")
            .exec(session -> choosePayment(session, AMOUNT))
            .exec(tryMax(3, "attempt")
                    .on(doIf(session -> session.getInt("attempt") > 0)
                            .then(pause(MizanApi.RETRY_AFTER))
                            .exec(MizanApi.pay(PAY)
                                    .check(jsonPath("$.transactionId").saveAs("transactionId")))))
            .exitHereIfFailed()
            .exec(PaymentsSimulation::rememberPayment)
            .exec(randomSwitch()
                    .on(percent(5)
                            .then(MizanApi.pay("Pay again with the same key")
                                    .check(jsonPath("$.transactionId").isEL("#{transactionId}")))));

    private final ScenarioBuilder looking = scenario("Customers look at their wallets")
            .exec(session ->
                    actAs(session, customers.get(ThreadLocalRandom.current().nextInt(customers.size()))))
            .exec(MizanApi.wallets("Wallets"))
            .exec(MizanApi.statement());

    /**
     * News arrives more or less in the order in which things happened. When somebody hears about the very last payment,
     * there is hardly any left. That must not take long, or the application has fallen behind.
     */
    private final ScenarioBuilder catchingUp = scenario("The news catches up")
            .exec(session -> choosePayment(session, LAST_AMOUNT))
            .exec(MizanApi.pay("Pay last"))
            .exitHereIfFailed()
            .exec(PaymentsSimulation::rememberPayment)
            .exec(session -> actAs(session, payment(session).recipient()))
            .group(CATCH_UP)
            .on(asLongAsDuring(session -> !hasHeard(session), PATIENCE)
                    .on(pause(A_MOMENT)
                            .exec(MizanApi.notifications()
                                    .check(jsonPath("$[0].amount")
                                            .ofInt()
                                            .optional()
                                            .saveAs("latestNews"))))
                    .exec(session -> hasHeard(session) ? session : session.markAsFailed()));

    private final ScenarioBuilder auditing = scenario("Every balance is right")
            .foreach(session -> customers, "customer")
            .on(exec(session -> actAs(session, session.get("customer")))
                    .exec(MizanApi.wallets("Final balance")
                            .check(jsonPath("$[0].balance").ofInt().is(PaymentsSimulation::expectedBalance))));

    private final ScenarioBuilder balancing = scenario("The books balance")
            .exec(MizanApi.signInAsOperator().check(jsonPath("$.accessToken").saveAs("token")))
            .exec(MizanApi.trialBalance()
                    .check(jsonPath("$.isBalanced").ofBoolean().is(true)));

    public PaymentsSimulation() {
        var payments = LOAD.payments(PAYMENTS_PER_SECOND, TIME);

        setUp(gettingReady
                        .injectOpen(atOnceUsers(1))
                        .andThen(opening.injectOpen(atOnceUsers(OPENING_AT_ONCE)))
                        .andThen(paying.injectOpen(payments), looking.injectOpen(payments))
                        .andThen(catchingUp.injectOpen(atOnceUsers(1)))
                        .andThen(auditing.injectOpen(atOnceUsers(1)), balancing.injectOpen(atOnceUsers(1))))
                .protocols(MizanApi.at(APP_URL))
                .maxDuration(TIME.plusMinutes(3))
                .slos(
                        slo.requests().errorCount().is(0),
                        slo.request(PAY).responseTime().percentile(95).lt(500),
                        slo.group(CATCH_UP).errorCount().is(0));
    }

    private Session choosePayment(Session session, int amount) {
        var payment = Payment.among(customers, amount);
        return actAs(session, payment.sender()).set("payment", payment);
    }

    private static Session rememberPayment(Session session) {
        payment(session).remember();
        return session;
    }

    private static Session actAs(Session session, Customer customer) {
        return session.set("token", customer.token()).set("walletId", customer.walletId());
    }

    private static int expectedBalance(Session session) {
        Customer customer = session.get("customer");
        return customer.expectedBalance().get();
    }

    private static boolean hasHeard(Session session) {
        return session.contains("latestNews") && session.getInt("latestNews") == LAST_AMOUNT;
    }

    private static Payment payment(Session session) {
        return session.get("payment");
    }
}
