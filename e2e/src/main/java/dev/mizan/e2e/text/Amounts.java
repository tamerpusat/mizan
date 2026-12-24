package dev.mizan.e2e.text;

import java.math.BigDecimal;
import java.math.BigInteger;
import lombok.experimental.UtilityClass;

@UtilityClass
public class Amounts {

    /**
     * Reads an amount as it is written on the screen or in a scenario, such as "−1.234,50" or "+1,234.50".
     * It always has two decimals, so the digits say it all, whichever separators the language uses.
     */
    public BigDecimal parse(String text) {
        var digits = text.replaceAll("\\D", "");
        if (!text.matches("[-−+]?[\\d.,]*\\d[.,]\\d{2}")) {
            throw new IllegalArgumentException("This is not an amount with two decimals: '" + text + "'");
        }
        var amount = new BigDecimal(new BigInteger(digits), 2);
        return text.matches("[-−].*") ? amount.negate() : amount;
    }
}
