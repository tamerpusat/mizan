package dev.mizan.e2e.glue;

import dev.mizan.e2e.api.MizanApi;
import dev.mizan.e2e.text.Texts;
import io.cucumber.picocontainer.CucumberPicoProvider;
import org.picocontainer.injectors.Provider;

@CucumberPicoProvider
public final class TextsProvider implements Provider {

    public Texts provide(MizanApi api) {
        return api.texts();
    }
}
