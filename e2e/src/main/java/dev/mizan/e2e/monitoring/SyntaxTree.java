package dev.mizan.e2e.monitoring;

import static java.util.stream.Collectors.joining;

import com.fasterxml.jackson.databind.JsonNode;
import java.util.LinkedHashSet;
import java.util.Set;
import java.util.TreeSet;
import java.util.stream.Stream;
import java.util.stream.StreamSupport;
import lombok.experimental.UtilityClass;

/** Finds out what a query looks for, from the way in which Prometheus itself has understood it. */
@UtilityClass
public class SyntaxTree {
    /**
     * Their values say how something has ended. Nobody makes everything go wrong for a test, so it is enough that
     * the label is there.
     */
    private static final Set<String> OUTCOMES =
            Set.of("aspnetcore_rate_limiting_result", "http_response_status_code", "mizan_outcome");

    /** The measurements that a query looks for, each of them as a query of its own. */
    public Set<String> seriesIn(JsonNode tree) {
        var series = new LinkedHashSet<String>();
        collect(tree, Set.of(), series);
        return series;
    }

    /** @param labels what the query groups its results by, so far up the tree */
    private void collect(JsonNode node, Set<String> labels, Set<String> series) {
        if (node.has("matchers")) {
            series.add(selector(node, labels));
            return;
        }

        var labelsBelow = new TreeSet<>(labels);
        if (!node.path("without").asBoolean()) {
            node.path("grouping").forEach(label -> labelsBelow.add(label.asText()));
        }
        node.forEach(child -> collect(child, labelsBelow, series));
    }

    private String selector(JsonNode node, Set<String> labels) {
        var name = node.path("name").asText();
        var conditions = stream(node.path("matchers"))
                .filter(matcher -> name.isEmpty() || !labelOf(matcher).equals("__name__"))
                .filter(matcher -> !OUTCOMES.contains(labelOf(matcher)))
                .map(matcher -> "%s%s\"%s\""
                        .formatted(labelOf(matcher), matcher.path("type").asText(), escaped(matcher)));
        var outcomes = stream(node.path("matchers")).map(SyntaxTree::labelOf).filter(OUTCOMES::contains);
        var mustExist = Stream.concat(outcomes, labels.stream()).distinct().map("%s!=\"\""::formatted);

        return Stream.concat(conditions, mustExist).collect(joining(", ", name + "{", "}"));
    }

    private String labelOf(JsonNode matcher) {
        return matcher.path("name").asText();
    }

    private String escaped(JsonNode matcher) {
        return matcher.path("value").asText().replace("\\", "\\\\").replace("\"", "\\\"");
    }

    static Stream<JsonNode> stream(JsonNode array) {
        return StreamSupport.stream(array.spliterator(), false);
    }
}
