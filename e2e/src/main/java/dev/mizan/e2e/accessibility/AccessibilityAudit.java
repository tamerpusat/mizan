package dev.mizan.e2e.accessibility;

import com.deque.html.axecore.results.Rule;
import com.deque.html.axecore.selenium.AxeBuilder;
import dev.mizan.e2e.browser.Browser;
import java.util.List;
import java.util.stream.Collectors;
import lombok.experimental.UtilityClass;

/** Checks a screen with axe-core against WCAG 2.2, levels A and AA, and against proven good practice. */
@UtilityClass
public class AccessibilityAudit {
    private static final List<String> STANDARDS =
            List.of("wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice");

    /** What is wrong with the screen that the browser shows, and where. */
    public List<String> violations(Browser browser) {
        var results = new AxeBuilder().withTags(STANDARDS).analyze(browser.driver());
        return results.getViolations().stream()
                .map(AccessibilityAudit::describe)
                .toList();
    }

    private String describe(Rule rule) {
        var places = rule.getNodes().stream()
                .map(node -> String.valueOf(node.getTarget()))
                .collect(Collectors.joining(", "));
        return "%s (%s, %s) at %s".formatted(rule.getHelp(), rule.getId(), rule.getImpact(), places);
    }
}
