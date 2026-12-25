package dev.mizan.e2e.framework;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assertions.assertThatThrownBy;

import dev.mizan.e2e.text.Language;
import dev.mizan.e2e.text.Texts;
import java.util.Map;
import org.testng.annotations.DataProvider;
import org.testng.annotations.Test;

public class TextsTest {
    private final Texts texts = new Texts(Map.of(
            Language.EN,
            Map.of(
                    "signIn.title", "Sign in",
                    "signIn.submit", "Sign in",
                    "send.recipient", "To wallet number",
                    "send.done", "{amount} sent.",
                    "statement.sent", "To {name}",
                    "news.received", "You received {amount} from {name}.",
                    "news.returned", "{amount} came back. {reason}",
                    "reason.closed", "The account is closed."),
            Language.TR,
            Map.of(
                    "signIn.title", "Giriş yapın",
                    "signIn.submit", "Giriş yap",
                    "send.recipient", "Alıcının cüzdan numarası",
                    "send.done", "{amount} gönderildi.",
                    "statement.sent", "Alıcı: {name}",
                    "news.received", "{name} size {amount} gönderdi.",
                    "news.returned", "{amount} geri döndü. {reason}",
                    "reason.closed", "Hesap kapalı.")));

    @DataProvider
    public Object[][] translations() {
        return new Object[][] {
            {"To Barış", "Alıcı: Barış"},
            {"1,250.75 TRY sent.", "1.250,75 TRY gönderildi."},
            // The gaps are not in the same order in both languages.
            {"You received 120.00 TRY from Ayşe.", "Ayşe size 120,00 TRY gönderdi."},
            // What fills the second gap is a text itself.
            {"60.00 TRY came back. The account is closed.", "60,00 TRY geri döndü. Hesap kapalı."},
            // This also fits "To {name}", but a text without a gap says exactly this.
            {"To wallet number", "Alıcının cüzdan numarası"},
            // These would do damage in a regular expression.
            {"To $1 (Ltd.) \\E", "Alıcı: $1 (Ltd.) \\E"},
        };
    }

    @Test(dataProvider = "translations")
    public void aTextIsFoundInTheOtherLanguage(String english, String turkish) {
        assertThat(texts.translate(english, Language.TR)).isEqualTo(turkish);
        assertThat(texts.translate(english, Language.EN)).isEqualTo(english);
    }

    @Test
    public void aTextThatTheInterfaceNeverSaysIsRefused() {
        assertThatThrownBy(() -> texts.translate("Money for nothing", Language.EN))
                .hasMessage("The interface never says 'Money for nothing'.");
    }

    @Test
    public void aTextWithTwoMeaningsIsRefused() {
        assertThatThrownBy(() -> texts.translate("Sign in", Language.TR))
                .hasMessageContaining("Giriş yapın")
                .hasMessageContaining("different things in different places");
    }
}
