package dev.mizan.e2e.glue;

import static java.util.Objects.requireNonNullElse;

import dev.mizan.e2e.browser.Device;
import dev.mizan.e2e.cast.Cast;
import dev.mizan.e2e.cast.Person;
import dev.mizan.e2e.config.Settings;
import dev.mizan.e2e.pages.StatementLine;
import dev.mizan.e2e.text.Amounts;
import dev.mizan.e2e.text.Language;
import dev.mizan.e2e.text.Money;
import dev.mizan.e2e.text.Texts;
import io.cucumber.java.DataTableType;
import io.cucumber.java.ParameterType;
import java.util.List;
import java.util.Locale;
import lombok.RequiredArgsConstructor;

/** The words that the scenarios are written with, and what they stand for. */
@RequiredArgsConstructor
public final class Vocabulary {
    private final Cast cast;
    private final Settings settings;
    private final Texts texts;

    @ParameterType("\\p{Lu}\\p{L}+|" + Cast.OPERATOR)
    public Person person(String name) {
        return cast.called(name);
    }

    @ParameterType("[\\d,]+\\.\\d{2} [A-Z]{3}")
    public Money money(String text) {
        return Money.parse(text);
    }

    @ParameterType("TRY|USD|EUR|GBP")
    public String currency(String code) {
        return code;
    }

    @ParameterType("desktop|phone")
    public Device device(String name) {
        return Device.valueOf(name.toUpperCase(Locale.ROOT));
    }

    @ParameterType("Turkish|English")
    public Language language(String name) {
        return name.equals("Turkish") ? Language.TR : Language.EN;
    }

    /** A text of the interface. Scenarios quote it in English, and get it in the language of this run. */
    @ParameterType("\"([^\"]*)\"")
    public String text(String english) {
        return texts.translate(english, settings.language());
    }

    @DataTableType
    public StatementLine statementLine(List<String> cells) {
        return new StatementLine(text(cells.get(0)), requireNonNullElse(cells.get(1), ""), Amounts.parse(cells.get(2)));
    }
}
