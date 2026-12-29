package dev.mizan.e2e.browser;

import dev.mizan.e2e.config.Settings;
import dev.mizan.e2e.text.Language;
import java.net.URI;
import java.time.Duration;
import java.time.Instant;
import java.util.Base64;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.CopyOnWriteArrayList;
import java.util.concurrent.atomic.AtomicInteger;
import java.util.concurrent.atomic.AtomicReference;
import java.util.function.UnaryOperator;
import lombok.Getter;
import org.openqa.selenium.By;
import org.openqa.selenium.OutputType;
import org.openqa.selenium.bidi.browsingcontext.BrowsingContext;
import org.openqa.selenium.bidi.browsingcontext.CaptureScreenshotParameters;
import org.openqa.selenium.bidi.browsingcontext.CaptureScreenshotParameters.Origin;
import org.openqa.selenium.bidi.module.LogInspector;
import org.openqa.selenium.bidi.module.Network;
import org.openqa.selenium.bidi.network.AddInterceptParameters;
import org.openqa.selenium.bidi.network.BaseParameters;
import org.openqa.selenium.bidi.network.BytesValue;
import org.openqa.selenium.bidi.network.Header;
import org.openqa.selenium.bidi.network.InterceptPhase;
import org.openqa.selenium.bidi.network.ProvideResponseParameters;
import org.openqa.selenium.bidi.network.UrlPattern;
import org.openqa.selenium.interactions.Actions;
import org.openqa.selenium.remote.RemoteWebDriver;

/** The browser of one person in one scenario, so nothing in it is ever left over from another test. */
public final class Browser implements AutoCloseable {
    /** An address of the site that runs no script. Opening it gives access to what the site remembers. */
    private static final String QUIET_PLACE = "/health/live";

    /** Well below the second that was asked for, because messages from a browser do not arrive on time. */
    private static final Duration AT_ONCE = Duration.ofMillis(500);

    private final URI site;
    private final BrowsingContext window;

    /** What cannot be reached, and how to reach it again. */
    private final Map<String, Runnable> outages = new ConcurrentHashMap<>();

    @Getter
    private final RemoteWebDriver driver;

    @Getter
    private final Ui ui;

    /** Errors that a user would not see, but that a developer has to know about. */
    @Getter
    private final List<String> scriptErrors = new CopyOnWriteArrayList<>();

    private Browser(Settings settings, RemoteWebDriver driver) {
        this.site = settings.appUrl();
        this.driver = driver;
        this.ui = new Ui(driver, settings.patience());
        this.window = new BrowsingContext(driver, driver.getWindowHandle());
        new LogInspector(driver).onJavaScriptException(error -> scriptErrors.add(error.getText()));
    }

    public static Browser start(Settings settings, Device device) {
        var driver = DriverFactory.start(settings);
        try {
            var browser = new Browser(settings, driver);
            browser.window.setViewport(device.width(), device.height());
            return browser;
        } catch (RuntimeException e) {
            // Otherwise nobody would ever close it, and a Grid only has so many.
            driver.quit();
            throw e;
        }
    }

    /** Opens the site like someone who has never been there: it remembers nothing. */
    public void visitForTheFirstTime() {
        open("/");
    }

    public void visit(Language language) {
        open(QUIET_PLACE);
        remember(language);
        open("/");
    }

    /**
     * Opens the site like someone who has already signed in. Only the scenarios about signing in go through
     * the form. For all others it would be a detour that costs time and that can fail.
     */
    public void visitSignedIn(String session, Language language) {
        open(QUIET_PLACE);
        remember(language);
        driver.executeScript("sessionStorage.setItem('mizan.user', arguments[0])", session);
        open("/");
    }

    public void reload() {
        driver.navigate().refresh();
    }

    /** From now on the server turns this session down, just as it does when the time of a session is up. */
    public void expireSession() {
        driver.executeScript("""
                const user = JSON.parse(sessionStorage.getItem('mizan.user'));
                sessionStorage.setItem('mizan.user', JSON.stringify({ ...user, accessToken: 'expired' }));
                """);
        reload();
    }

    /** What the page tells screen readers and search engines about its language. */
    public String declaredLanguage() {
        return driver.findElement(By.tagName("html")).getDomAttribute("lang");
    }

    /**
     * Lets the next request to this path reach the server, and cuts the connection before the answer gets
     * here. To the user it looks as if nothing had happened, although it has.
     */
    public void loseNextAnswerFrom(String path) {
        var network = new Network(driver);
        network.onResponseStarted(response -> {
            if (isHeldBack(response, path)) {
                response.getIntercepts().forEach(network::removeIntercept);
                network.failRequest(response.getRequest().getRequestId());
            }
        });
        network.addIntercept(new AddInterceptParameters(InterceptPhase.RESPONSE_STARTED)
                .urlPattern(new UrlPattern().pathname(path)));
    }

    /**
     * Answers the next requests to this path as the server does when it has too much to do: it turns them away
     * without having looked at them, and asks to come back in a second. Coming back at once does not help. It is
     * turned away as well, and does not count.
     */
    public void turnAwayNextRequestsTo(String path, int count) {
        var network = new Network(driver);
        var left = new AtomicInteger(count);
        var latest = new AtomicReference<>(Instant.EPOCH);
        network.onBeforeRequestSent(request -> {
            if (isHeldBack(request, path)) {
                var now = Instant.now();
                var hasWaited = latest.getAndSet(now).isBefore(now.minus(AT_ONCE));
                if (hasWaited && left.decrementAndGet() == 0) {
                    request.getIntercepts().forEach(network::removeIntercept);
                }
                network.provideResponse(
                        new ProvideResponseParameters(request.getRequest().getRequestId())
                                .statusCode(503)
                                .headers(List.of(header("Retry-After", "1"))));
            }
        });
        network.addIntercept(new AddInterceptParameters(InterceptPhase.BEFORE_REQUEST_SENT)
                .urlPattern(new UrlPattern().pathname(path)));
    }

    /** From now on, every request to this path fails as if the service behind it had died. The others go on. */
    public void cutOff(String path) {
        outages.put(path, answerInsteadOfServer(path, answer -> answer.statusCode(502)));
    }

    public void reconnect(String path) {
        outages.remove(path).run();
    }

    /** From now on, every request to this path gets the same answer, so that a picture of it is always the same. */
    public void answerAlways(String path, String json) {
        answerInsteadOfServer(
                path,
                answer -> answer.statusCode(200)
                        .headers(List.of(header("Content-Type", "application/json")))
                        .body(new BytesValue(BytesValue.Type.STRING, json)));
    }

    /** @return how to stop doing that */
    private Runnable answerInsteadOfServer(String path, UnaryOperator<ProvideResponseParameters> answer) {
        var network = new Network(driver);
        network.onBeforeRequestSent(request -> {
            if (isHeldBack(request, path)) {
                network.provideResponse(answer.apply(
                        new ProvideResponseParameters(request.getRequest().getRequestId())));
            }
        });
        var intercept = network.addIntercept(new AddInterceptParameters(InterceptPhase.BEFORE_REQUEST_SENT)
                .urlPattern(new UrlPattern().pathname(path)));
        return () -> network.removeIntercept(intercept);
    }

    /** Whoever holds back one path also hears of what others hold back, and must leave that to them. */
    private static boolean isHeldBack(BaseParameters event, String path) {
        return event.isBlocked()
                && URI.create(event.getRequest().getUrl()).getPath().equals(path);
    }

    private static Header header(String name, String value) {
        return new Header(name, new BytesValue(BytesValue.Type.STRING, value));
    }

    /** What is on the screen at this moment. */
    public byte[] screenshot() {
        return driver.getScreenshotAs(OutputType.BYTES);
    }

    /**
     * A picture of the whole page that comes out the same every time.
     *
     * @param varying what differs from run to run, such as dates: CSS selectors, and the text to show instead
     */
    public byte[] photograph(Map<String, String> varying) {
        // Out of the way, because a button looks different under the pointer. This takes two steps, because
        // Firefox believes that the pointer starts at 0,0, whatever was clicked, and would skip going there.
        new Actions(driver).moveToLocation(1, 1).moveToLocation(0, 0).perform();
        driver.executeAsyncScript("""
                const [varying, done] = arguments;
                for (const [selector, text] of Object.entries(varying)) {
                  for (const element of document.querySelectorAll(selector)) {
                    element[element.matches('input') ? 'value' : 'textContent'] = text;
                  }
                }
                for (const element of document.querySelectorAll('*')) element.style.scrollbarWidth = 'none';
                document.activeElement?.blur();
                document.fonts.ready.then(() => requestAnimationFrame(() => requestAnimationFrame(() => done())));
                """, varying);
        var picture = window.captureScreenshot(new CaptureScreenshotParameters().origin(Origin.DOCUMENT));
        return Base64.getDecoder().decode(picture);
    }

    @Override
    public void close() {
        driver.quit();
    }

    private void open(String path) {
        driver.get(site.resolve(path).toString());
    }

    private void remember(Language language) {
        driver.executeScript("localStorage.setItem('mizan.language', arguments[0])", language.code());
    }
}
