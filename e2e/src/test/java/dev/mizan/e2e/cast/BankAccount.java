package dev.mizan.e2e.cast;

import java.util.Arrays;
import lombok.Getter;
import lombok.RequiredArgsConstructor;

/**
 * Accounts at the test bank. Their last four digits decide what the bank does, so every scenario gets the bank that it
 * needs, and none gets in the way of another one.
 */
@RequiredArgsConstructor
public enum BankAccount {
    GOOD("pays", "TR45 0099 9000 0000 0000 0000 01"),
    CLOSED("finds out that the account is closed", "TR18 0099 9000 0000 0000 0000 02"),
    WITHOUT_ANSWER("loses its first answer", "TR88 0099 9000 0000 0000 0000 03"),
    WITHOUT_REPORT("forgets to report what it has done", "TR61 0099 9000 0000 0000 0000 04"),
    WITH_TWO_REPORTS("reports everything twice", "TR34 0099 9000 0000 0000 0000 05"),
    OF_SOMEBODY_ELSE("says that the account is somebody else's", "TR07 0099 9000 0000 0000 0000 06");

    /** What the bank does, in the words of a scenario. */
    private final String habit;

    @Getter
    private final String iban;

    public static BankAccount atBankThat(String habit) {
        return Arrays.stream(values())
                .filter(account -> account.habit.equals(habit))
                .findFirst()
                .orElseThrow(() -> new IllegalArgumentException("There is no bank that " + habit));
    }
}
