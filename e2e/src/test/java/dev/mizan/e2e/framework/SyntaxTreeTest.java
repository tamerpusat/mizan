package dev.mizan.e2e.framework;

import static org.assertj.core.api.Assertions.assertThat;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.ObjectMapper;
import dev.mizan.e2e.monitoring.SyntaxTree;
import java.util.Set;
import org.testng.annotations.Test;

public class SyntaxTreeTest {

    @Test
    public void aSeriesIsLookedForWithItsConditions() throws JsonProcessingException {
        assertThat(seriesIn(selector("payments_total", condition("service", "=", "ledger"))))
                .containsExactly("payments_total{service=\"ledger\"}");
    }

    @Test
    public void bothSidesOfACalculationCount() throws JsonProcessingException {
        var tree = """
                {"type": "binaryExpr", "op": "/", "matching": null, "lhs": %s, "rhs": {"type": "parenExpr", "expr": %s}}
                """.formatted(selector("used", ""), selector("available", ""));

        assertThat(seriesIn(tree)).containsExactly("used{}", "available{}");
    }

    @Test
    public void whatIsGroupedByHasToExist() throws JsonProcessingException {
        var tree = """
                {"type": "aggregation", "op": "max", "grouping": ["queue"], "without": false, "expr":
                  {"type": "call", "func": {"name": "rate"}, "args": [%s]}}
                """.formatted(selector("messages_total", ""));

        assertThat(seriesIn(tree)).containsExactly("messages_total{queue!=\"\"}");
    }

    @Test
    public void whatIsLeftOutDoesNotHaveToExist() throws JsonProcessingException {
        var tree = """
                {"type": "aggregation", "op": "sum", "grouping": ["queue"], "without": true, "expr": %s}
                """.formatted(selector("messages_total", ""));

        assertThat(seriesIn(tree)).containsExactly("messages_total{}");
    }

    /** Otherwise the tests could only run while something is going wrong. */
    @Test
    public void nothingHasToGoWrong() throws JsonProcessingException {
        assertThat(seriesIn(selector("payments_total", condition("mizan_outcome", "=", "failed"))))
                .containsExactly("payments_total{mizan_outcome!=\"\"}");
    }

    @Test
    public void theNameCanBeAPattern() throws JsonProcessingException {
        assertThat(seriesIn(selector("", condition("__name__", "=~", "used|waiting"))))
                .containsExactly("{__name__=~\"used|waiting\"}");
    }

    private static Set<String> seriesIn(String tree) throws JsonProcessingException {
        return SyntaxTree.seriesIn(new ObjectMapper().readTree(tree));
    }

    /** This is how Prometheus describes them. */
    private static String selector(String name, String condition) {
        var nameAsCondition = name.isEmpty() ? "" : condition("__name__", "=", name);
        var separator = name.isEmpty() || condition.isEmpty() ? "" : ", ";
        return """
                {"type": "vectorSelector", "name": "%s", "offset": 0, "matchers": [%s]}
                """.formatted(name, condition + separator + nameAsCondition);
    }

    private static String condition(String label, String type, String value) {
        return """
                {"name": "%s", "type": "%s", "value": "%s"}""".formatted(label, type, value);
    }
}
