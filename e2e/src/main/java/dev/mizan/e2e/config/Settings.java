package dev.mizan.e2e.config;

import dev.mizan.e2e.text.Language;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URI;
import java.time.Duration;
import java.util.Locale;
import java.util.NoSuchElementException;
import java.util.Optional;
import java.util.Properties;
import java.util.function.Function;
import java.util.stream.Stream;

/** Where the tests run, and how. The values and their meaning are in e2e.properties. */
public record Settings(
        URI appUrl,
        URI apiUrl,
        Optional<URI> gridUrl,
        URI grafanaUrl,
        BrowserType browser,
        boolean headless,
        Language language,
        Duration patience,
        boolean updatesBaselines,
        String operatorEmail,
        String operatorPassword) {

    /** A system property wins over an environment variable, and both win over the default. */
    public static Settings load() {
        var defaults = readDefaults();
        return from(name -> Stream.of(
                        System.getProperty(name), System.getenv(variableFor(name)), defaults.getProperty(name))
                .filter(value -> value != null && !value.isBlank())
                .findFirst());
    }

    public static Settings from(Function<String, Optional<String>> source) {
        Function<String, String> required = name -> source.apply(name)
                .orElseThrow(() -> new NoSuchElementException("The setting '" + name + "' is missing."));

        var appUrl = URI.create(required.apply("app.url"));
        return new Settings(
                appUrl,
                source.apply("api.url").map(URI::create).orElse(appUrl),
                source.apply("grid.url").map(URI::create),
                URI.create(required.apply("grafana.url")),
                BrowserType.valueOf(required.apply("browser").toUpperCase(Locale.ROOT)),
                Boolean.parseBoolean(required.apply("headless")),
                Language.valueOf(required.apply("language").toUpperCase(Locale.ROOT)),
                Duration.ofSeconds(Long.parseLong(required.apply("patience.seconds"))),
                Boolean.parseBoolean(required.apply("baselines.update")),
                required.apply("operator.email"),
                required.apply("operator.password"));
    }

    /** The prefix matters: names like LANGUAGE and BROWSER already mean something else on many computers. */
    private static String variableFor(String name) {
        return "E2E_" + name.toUpperCase(Locale.ROOT).replace('.', '_');
    }

    private static Properties readDefaults() {
        var defaults = new Properties();
        try (var file = Settings.class.getResourceAsStream("/e2e.properties")) {
            defaults.load(file);
        } catch (IOException e) {
            throw new UncheckedIOException(e);
        }
        return defaults;
    }
}
