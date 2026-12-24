package dev.mizan.e2e.text;

import java.math.BigDecimal;
import java.text.NumberFormat;
import java.util.Locale;
import lombok.RequiredArgsConstructor;

/** A language of the interface. */
@RequiredArgsConstructor
public enum Language {
    TR(Locale.of("tr", "TR")),
    EN(Locale.UK);

    private final Locale locale;

    /** The code that the application uses for this language. */
    public String code() {
        return locale.getLanguage();
    }

    /** 1234.5 is "1.234,50" in Turkish and "1,234.50" in English. */
    String format(BigDecimal amount) {
        var format = NumberFormat.getInstance(locale);
        format.setMinimumFractionDigits(2);
        format.setMaximumFractionDigits(2);
        return format.format(amount);
    }
}
