package dev.mizan.e2e.glue;

import java.time.Duration;
import java.util.function.Consumer;
import org.awaitility.Awaitility;
import org.awaitility.core.ConditionFactory;
import org.awaitility.core.ConditionTimeoutException;

public final class Eventually {

    private Eventually() {}

    /**
     * The screen follows the server within moments, so an expectation gets some time to come true.
     *
     * @param place where to look. Asking for it separately has a reason: whatever it takes to get there, such
     *     as starting a browser on a busy computer, is over before the time starts to run.
     */
    public static <T> void eventually(T place, Consumer<T> expectation) {
        await(Awaitility.await(), place, expectation);
    }

    /** For places that are slower to follow than a screen. */
    public static <T> void eventually(T place, Duration patience, Consumer<T> expectation) {
        await(Awaitility.await().atMost(patience).pollInterval(Duration.ofSeconds(1)), place, expectation);
    }

    private static <T> void await(ConditionFactory time, T place, Consumer<T> expectation) {
        try {
            time.untilAsserted(() -> expectation.accept(place));
        } catch (ConditionTimeoutException e) {
            // The report counts an unmet expectation as a defect of the site, and all other exceptions as a
            // defect of the tests. So it has to see the expectation, and not that the time was up.
            if (e.getCause() instanceof AssertionError unmetExpectation) {
                throw unmetExpectation;
            }
            throw e;
        }
    }
}
