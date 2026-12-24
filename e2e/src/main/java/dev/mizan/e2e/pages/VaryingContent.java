package dev.mizan.e2e.pages;

import java.util.Map;
import lombok.experimental.UtilityClass;

/** The parts of the screens that are different in every run. */
@UtilityClass
public class VaryingContent {
    /** Where these parts are, as CSS selectors, and what a picture shows in their place. */
    public final Map<String, String> REPLACEMENTS = Map.of(
            ".moment, time", "31\u00a0Dec\u00a02030 12:00",
            "[data-testid='wallet-number'], [data-testid='transaction'] .figure, [data-testid='lookup-number']",
                    "MZ00 0000 0000 0000",
            "[data-testid='trial-balance-status']", "…",
            "[data-testid='trial-balance-line'] .number", "0.00");
}
