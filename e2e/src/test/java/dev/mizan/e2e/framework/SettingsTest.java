package dev.mizan.e2e.framework;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assertions.assertThatThrownBy;

import dev.mizan.e2e.config.BrowserType;
import dev.mizan.e2e.config.Settings;
import dev.mizan.e2e.text.Language;
import java.net.URI;
import java.util.HashMap;
import java.util.Map;
import java.util.NoSuchElementException;
import java.util.Optional;
import org.testng.annotations.Test;

public class SettingsTest {
    private static final Map<String, String> COMPLETE = Map.of(
            "app.url", "http://localhost:8080",
            "grafana.url", "http://localhost:3000",
            "browser", "chrome",
            "headless", "true",
            "language", "tr",
            "patience.seconds", "10",
            "baselines.update", "false",
            "operator.email", "operator@example.test",
            "operator.password", "secret");

    @Test
    public void theBrowserAndTheLanguageAreReadWithoutRegardToCase() {
        var settings = settingsWith("browser", "Firefox", "language", "en");

        assertThat(settings.browser()).isEqualTo(BrowserType.FIREFOX);
        assertThat(settings.language()).isEqualTo(Language.EN);
    }

    @Test
    public void theApiIsAtTheAddressOfTheApplicationUnlessItHasItsOwn() {
        assertThat(settingsWith().apiUrl()).isEqualTo(URI.create("http://localhost:8080"));
        assertThat(settingsWith("api.url", "http://elsewhere:9090").apiUrl())
                .isEqualTo(URI.create("http://elsewhere:9090"));
    }

    @Test
    public void aSettingThatIsMissingIsNamed() {
        var incomplete = new HashMap<>(COMPLETE);
        incomplete.remove("browser");

        assertThatThrownBy(() -> Settings.from(name -> Optional.ofNullable(incomplete.get(name))))
                .isInstanceOf(NoSuchElementException.class)
                .hasMessageContaining("'browser'");
    }

    @Test
    public void aSystemPropertyWinsOverTheDefault() {
        assertThat(Settings.load().patience()).hasSeconds(10);

        System.setProperty("patience.seconds", "3");
        try {
            assertThat(Settings.load().patience()).hasSeconds(3);
        } finally {
            System.clearProperty("patience.seconds");
        }
    }

    private static Settings settingsWith(String... namesAndValues) {
        var values = new HashMap<>(COMPLETE);
        for (var i = 0; i < namesAndValues.length; i += 2) {
            values.put(namesAndValues[i], namesAndValues[i + 1]);
        }
        return Settings.from(name -> Optional.ofNullable(values.get(name)));
    }
}
