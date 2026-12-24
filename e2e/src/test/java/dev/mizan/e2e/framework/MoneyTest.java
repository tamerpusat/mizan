package dev.mizan.e2e.framework;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assertions.assertThatThrownBy;

import dev.mizan.e2e.text.Amounts;
import dev.mizan.e2e.text.Money;
import java.math.BigDecimal;
import org.testng.annotations.DataProvider;
import org.testng.annotations.Test;

public class MoneyTest {

    @DataProvider
    public Object[][] amounts() {
        return new Object[][] {
            {"1.234,50", "1234.50"},
            {"1,234.50", "1234.50"},
            {"+0,07", "0.07"},
            {"-250.75", "-250.75"},
            // The site uses the real minus sign, which is another character than the hyphen.
            {"\u2212250,75", "-250.75"},
            {"1.000.000,00", "1000000.00"},
        };
    }

    @Test(dataProvider = "amounts")
    public void anAmountIsReadInBothLanguages(String written, String expected) {
        assertThat(Amounts.parse(written)).isEqualTo(new BigDecimal(expected));
    }

    @DataProvider
    public Object[][] otherTexts() {
        return new Object[][] {{""}, {"1.250"}, {"12"}, {"TRY"}, {"1,234.5"}, {"12.00 TRY"}};
    }

    @Test(dataProvider = "otherTexts")
    public void anythingElseIsNotMistakenForAnAmount(String text) {
        assertThatThrownBy(() -> Amounts.parse(text)).isInstanceOf(IllegalArgumentException.class);
    }

    @Test
    public void theSameMoneyIsEqualHoweverItIsWritten() {
        assertThat(Money.parse("1.234,50 TRY")).isEqualTo(Money.parse("1,234.50 TRY"));
        assertThat(Money.parse("1.234,50 TRY")).isNotEqualTo(Money.parse("1.234,50 EUR"));
    }
}
