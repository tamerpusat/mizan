package dev.mizan.e2e.steps;

import static dev.mizan.e2e.glue.Eventually.eventually;
import static org.assertj.core.api.Assertions.assertThat;

import dev.mizan.e2e.api.MizanApi;
import dev.mizan.e2e.monitoring.Grafana;
import dev.mizan.e2e.monitoring.Need;
import io.cucumber.java.en.Then;
import java.time.Duration;
import java.util.List;
import lombok.RequiredArgsConstructor;

@RequiredArgsConstructor
public final class MonitoringSteps {
    /** The services report every five seconds, and the broker is asked every fifteen. */
    private static final Duration A_FEW_REPORTS = Duration.ofSeconds(45);

    private final Grafana grafana;
    private final MizanApi api;

    @Then("every chart finds what it looks for")
    public void everyChartFindsWhatItLooksFor() {
        areMeasured(grafana.needsOfCharts());
    }

    @Then("every alert finds what it looks for")
    public void everyAlertFindsWhatItLooksFor() {
        areMeasured(grafana.needsOfAlerts());
    }

    @Then("the trace of this payment leads through {string}")
    public void traceLeadsThrough(String services) {
        eventually(
                grafana,
                A_FEW_REPORTS,
                monitoring -> assertThat(monitoring.servicesIn(api.latestTrace()))
                        .containsExactlyInAnyOrder(services.split(", ")));
    }

    private void areMeasured(List<Need> needs) {
        assertThat(needs).isNotEmpty();
        eventually(
                grafana,
                A_FEW_REPORTS,
                monitoring -> assertThat(needs)
                        .filteredOn(need -> !monitoring.has(need))
                        .as("what nobody measures")
                        .isEmpty());
    }
}
