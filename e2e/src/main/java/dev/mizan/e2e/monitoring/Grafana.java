package dev.mizan.e2e.monitoring;

import static dev.mizan.e2e.monitoring.SyntaxTree.stream;
import static io.restassured.RestAssured.given;

import com.fasterxml.jackson.databind.JsonNode;
import dev.mizan.e2e.config.Settings;
import io.restassured.builder.RequestSpecBuilder;
import io.restassured.specification.RequestSpecification;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/** Sees what Grafana sees: the charts, the alerts, what is measured for them, and where every request has been. */
public final class Grafana {
    private static final String PROMETHEUS = "/api/datasources/proxy/uid/prometheus/api/v1";
    private static final String TEMPO = "/api/datasources/proxy/uid/tempo/api";

    private final RequestSpecification requests;

    public Grafana(Settings settings) {
        requests = new RequestSpecBuilder().setBaseUri(settings.grafanaUrl()).build();
    }

    /** What the charts of the dashboard look for. */
    public List<Need> needsOfCharts() {
        return stream(read("/api/dashboards/uid/mizan", Map.of()).at("/dashboard/panels"))
                .flatMap(panel -> stream(panel.path("targets"))
                        .flatMap(target -> needsOf(panel.path("title"), target.path("expr"))))
                .distinct()
                .toList();
    }

    /** What the alerts look for. */
    public List<Need> needsOfAlerts() {
        return stream(read(PROMETHEUS + "/rules", Map.of()).at("/data/groups"))
                .flatMap(group -> stream(group.path("rules")))
                .flatMap(rule -> needsOf(rule.path("name"), rule.path("query")))
                .distinct()
                .toList();
    }

    /** Whether it is measured at this moment. */
    public boolean has(Need need) {
        var answer = read(PROMETHEUS + "/query", Map.of("query", "count(%s)".formatted(need.series())));
        return !answer.at("/data/result").isEmpty();
    }

    /** The services that a request has been through, whether they were asked or heard of it in a message. */
    public Set<String> servicesIn(String trace) {
        var response = given(requests).get(TEMPO + "/v2/traces/" + trace);
        if (response.statusCode() == 404) {
            return Set.of();
        }

        return stream(response.then()
                        .statusCode(200)
                        .extract()
                        .as(JsonNode.class)
                        .at("/trace/resourceSpans"))
                .flatMap(part -> stream(part.at("/resource/attributes")))
                .filter(attribute -> attribute.path("key").asText().equals("service.name"))
                .map(attribute -> attribute.at("/value/stringValue").asText())
                .collect(Collectors.toSet());
    }

    private Stream<Need> needsOf(JsonNode purpose, JsonNode query) {
        // Grafana fills these in, depending on how much of the time is on the screen.
        var complete = query.asText().replace("$__rate_interval", "1m").replace("$__range", "15m");
        var tree = read(PROMETHEUS + "/parse_query", Map.of("query", complete)).path("data");
        return SyntaxTree.seriesIn(tree).stream().map(series -> new Need(purpose.asText(), series));
    }

    private JsonNode read(String path, Map<String, String> parameters) {
        return given(requests)
                .queryParams(parameters)
                .get(path)
                .then()
                .statusCode(200)
                .extract()
                .as(JsonNode.class);
    }
}
