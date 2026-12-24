package dev.mizan.e2e.glue;

import static org.assertj.core.api.Assertions.assertThat;

import dev.mizan.e2e.api.MizanApi;
import dev.mizan.e2e.cast.Cast;
import dev.mizan.e2e.cast.Person;
import dev.mizan.e2e.config.Settings;
import dev.mizan.e2e.report.Evidence;
import io.cucumber.java.After;
import io.cucumber.java.BeforeAll;
import io.cucumber.java.Scenario;
import java.net.URI;
import java.time.Duration;
import java.util.Map;
import lombok.RequiredArgsConstructor;
import org.assertj.core.api.Assumptions;
import org.assertj.core.configuration.PreferredAssumptionException;
import org.awaitility.Awaitility;

/** What happens around the scenarios. */
@RequiredArgsConstructor
public final class Hooks {
    private final Cast cast;

    @BeforeAll
    public static void prepare() {
        var settings = Settings.load();

        Assumptions.setPreferredAssumptionException(PreferredAssumptionException.JUNIT5);
        Awaitility.setDefaultTimeout(settings.patience());
        Awaitility.setDefaultPollInterval(Duration.ofMillis(100));
        Awaitility.setDefaultPollDelay(Duration.ZERO);
        // A browser takes orders from one thread at a time: the one of its scenario.
        Awaitility.pollInSameThread();

        // Containers take a moment to start. If they do not, one clear message is better than many failures.
        Awaitility.await("The application at %s, which has to be running,".formatted(settings.apiUrl()))
                .atMost(Duration.ofMinutes(1))
                .ignoreExceptions()
                .until(new MizanApi(settings)::isReady);

        Evidence.environment(Map.of(
                "Application", settings.appUrl().toString(),
                "Browser", settings.browser().name(),
                "Grid", settings.gridUrl().map(URI::toString).orElse("none, the browsers run on this computer"),
                "Language", settings.language().name()));
    }

    @After
    public void leaveTheStage(Scenario scenario) {
        try {
            if (scenario.isFailed()) {
                cast.everyone().forEach(Hooks::showScreen);
            }
            cast.everyone().forEach(Hooks::checkForScriptErrors);
        } finally {
            cast.everyone().forEach(Person::close);
        }
    }

    private static void showScreen(Person person) {
        person.openBrowser()
                .ifPresent(browser -> Evidence.screenshot("The screen of " + person.name(), browser.screenshot()));
    }

    /** A scenario can go well while the scripts of the site are failing behind the scenes. */
    private static void checkForScriptErrors(Person person) {
        person.openBrowser()
                .ifPresent(browser -> assertThat(browser.scriptErrors())
                        .as("script errors in the browser of " + person.name())
                        .isEmpty());
    }
}
