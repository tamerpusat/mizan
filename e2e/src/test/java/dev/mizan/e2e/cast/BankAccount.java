package dev.mizan.e2e.cast;

import java.util.Arrays;
import lombok.Getter;
import lombok.RequiredArgsConstructor;

/**
 * Accounts at the test bank. When it has to pay, their last four digits decide what it does. When a customer pays, they
 * choose it on the payment page. So every scenario gets the bank that it needs, and none gets in the way of another one.
 */
@RequiredArgsConstructor
public enum BankAccount {
    GOOD("pays", "TR45 0099 9000 0000 0000 0000 01", "Reliable"),
    CLOSED("finds out that the account is closed", "TR18 0099 9000 0000 0000 0000 02", "Closed"),
    WITHOUT_ANSWER("loses its first answer", "TR88 0099 9000 0000 0000 0000 03", "LosesAnswer"),
    WITHOUT_REPORT("forgets to report what it has done", "TR61 0099 9000 0000 0000 0000 04", "LosesReport"),
    WITH_TWO_REPORTS("reports everything twice", "TR34 0099 9000 0000 0000 0000 05", "ReportsTwice"),
    OF_SOMEBODY_ELSE("says that the account is somebody else's", "TR07 0099 9000 0000 0000 0000 06", "ChecksName"),
    PAID_TWICE("pays twice", "TR77 0099 9000 0000 0000 0000 07", "PaysTwice"),
    KEPT_SECRET("never says that it has got the money", GOOD.iban, "KeepsSilent"),
    ONLY_PROMISED("says that it has got money that never comes", GOOD.iban, "OnlyPromises");

    /** What the bank does, in the words of a scenario. */
    private final String habit;

    @Getter
    private final String iban;

    /** What the bank does, in its own words. */
    @Getter
    private final String code;

    public static BankAccount atBankThat(String habit) {
        return Arrays.stream(values())
                .filter(account -> account.habit.equals(habit))
                .findFirst()
                .orElseThrow(() -> new IllegalArgumentException("There is no bank that " + habit));
    }
}
