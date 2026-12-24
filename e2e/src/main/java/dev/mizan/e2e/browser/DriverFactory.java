package dev.mizan.e2e.browser;

import dev.mizan.e2e.config.Settings;
import java.net.URI;
import java.util.function.Function;
import lombok.SneakyThrows;
import lombok.experimental.UtilityClass;
import org.openqa.selenium.chrome.ChromeDriver;
import org.openqa.selenium.chrome.ChromeOptions;
import org.openqa.selenium.chromium.ChromiumOptions;
import org.openqa.selenium.edge.EdgeDriver;
import org.openqa.selenium.edge.EdgeOptions;
import org.openqa.selenium.firefox.FirefoxDriver;
import org.openqa.selenium.firefox.FirefoxOptions;
import org.openqa.selenium.remote.AbstractDriverOptions;
import org.openqa.selenium.remote.RemoteWebDriver;

/** Starts a browser: on the Grid if there is one, or else on this computer. The only place that knows how. */
@UtilityClass
class DriverFactory {

    RemoteWebDriver start(Settings settings) {
        return switch (settings.browser()) {
            case CHROME -> start(settings, chromium(new ChromeOptions(), settings), ChromeDriver::new);
            case EDGE -> start(settings, chromium(new EdgeOptions(), settings), EdgeDriver::new);
            case FIREFOX -> start(settings, firefox(settings), FirefoxDriver::new);
        };
    }

    private <T extends AbstractDriverOptions<?>> RemoteWebDriver start(
            Settings settings, T options, Function<T, RemoteWebDriver> startHere) {
        // Opens a second, two-way connection (WebDriver BiDi), so that the browser can report on its own.
        options.setCapability("webSocketUrl", true);
        return settings.gridUrl().map(grid -> startOn(grid, options)).orElseGet(() -> startHere.apply(options));
    }

    @SneakyThrows
    private RemoteWebDriver startOn(URI grid, AbstractDriverOptions<?> options) {
        return new RemoteWebDriver(grid.toURL(), options);
    }

    /** Animations only make tests wait and pictures differ, so every browser is asked to leave them out. */
    private <T extends ChromiumOptions<T>> T chromium(T options, Settings settings) {
        options.addArguments("--force-prefers-reduced-motion", "--hide-scrollbars");
        // A Grid has a screen, so there the browser can look exactly like the ones of real people.
        var isHeadless = settings.headless() && settings.gridUrl().isEmpty();
        return isHeadless ? options.addArguments("--headless=new") : options;
    }

    private FirefoxOptions firefox(Settings settings) {
        var options = new FirefoxOptions().addPreference("ui.prefersReducedMotion", 1);
        // On a Grid, windows share a screen. Firefox treats a page as hidden while another window covers it
        // completely, and the site does not refresh hidden pages. Without a screen, nothing is ever covered.
        return settings.headless() ? options.addArguments("-headless") : options;
    }
}
