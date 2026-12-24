package dev.mizan.e2e.text;

import static java.util.function.Function.identity;
import static java.util.stream.Collectors.toMap;

import java.util.Map;
import java.util.Optional;
import java.util.function.UnaryOperator;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/** A text with gaps, such as "You received {amount} from {counterparty}." */
final class Template {
    private static final Pattern GAP = Pattern.compile("\\{(\\w+)}");

    private final String text;
    private final Pattern pattern;

    Template(String text) {
        this.text = text;
        this.pattern = Pattern.compile("\\Q" + GAP.matcher(text).replaceAll("\\\\E(?<$1>.+)\\\\Q") + "\\E");
    }

    /** What is in the gaps, if the given text was made from this template. */
    Optional<Map<String, String>> read(String filledIn) {
        var matcher = pattern.matcher(filledIn);
        return matcher.matches()
                ? Optional.of(matcher.namedGroups().keySet().stream().collect(toMap(identity(), matcher::group)))
                : Optional.empty();
    }

    String fill(UnaryOperator<String> valueOf) {
        return GAP.matcher(text).replaceAll(gap -> Matcher.quoteReplacement(valueOf.apply(gap.group(1))));
    }
}
