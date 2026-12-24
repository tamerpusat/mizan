package dev.mizan.e2e.text;

import java.math.BigDecimal;

/** An amount in a currency. It always has two decimals, so that equal amounts are equal objects. */
public record Money(BigDecimal amount, String currency) {

    /** Reads what the screen or a scenario says, such as "1.234,50 TRY" or "1,234.50 TRY". */
    public static Money parse(String text) {
        var parts = text.split(" ");
        return new Money(Amounts.parse(parts[0]), parts[1]);
    }
}
