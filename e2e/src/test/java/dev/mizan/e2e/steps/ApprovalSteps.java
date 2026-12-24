package dev.mizan.e2e.steps;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assumptions.assumeThat;

import dev.mizan.e2e.accessibility.AccessibilityAudit;
import dev.mizan.e2e.cast.Person;
import dev.mizan.e2e.config.Settings;
import dev.mizan.e2e.pages.VaryingContent;
import dev.mizan.e2e.report.Evidence;
import dev.mizan.e2e.visual.Baselines;
import io.cucumber.java.en.Then;
import lombok.RequiredArgsConstructor;

/** The checks of a screen as a whole. */
@RequiredArgsConstructor
public final class ApprovalSteps {
    private final Settings settings;
    private final Baselines baselines;

    @Then("the screen of {person} is accessible")
    public void isAccessible(Person person) {
        assertThat(AccessibilityAudit.violations(person.browser())).isEmpty();
    }

    @Then("the screen of {person} looks like the approved picture {string}")
    public void looksLike(Person person, String name) {
        assumeThat(settings.gridUrl())
                .as("a Grid, because only its browsers draw every pixel the same way on every computer")
                .isPresent();

        var picture = person.browser().photograph(VaryingContent.REPLACEMENTS);
        if (settings.updatesBaselines()) {
            baselines.approve(name, picture);
            return;
        }

        var diff = baselines.compare(name, picture);
        if (diff.changedPixels() > 0) {
            Evidence.difference(name, diff);
        }
        assertThat(diff.changedPixels())
                .as("pixels that differ from the approved picture '%s'", name)
                .isZero();
    }
}
