package dev.mizan.e2e.glue;

import dev.mizan.e2e.config.Settings;
import io.cucumber.picocontainer.CucumberPicoProvider;
import org.picocontainer.injectors.Provider;

@CucumberPicoProvider
public final class SettingsProvider implements Provider {

    public Settings provide() {
        return Settings.load();
    }
}
