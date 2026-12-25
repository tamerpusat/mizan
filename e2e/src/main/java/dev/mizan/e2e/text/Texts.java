package dev.mizan.e2e.text;

import static java.util.stream.Collectors.toMap;

import java.util.EnumMap;
import java.util.List;
import java.util.Map;
import java.util.regex.Pattern;

/**
 * Everything that the interface can say, taken from the application under test. Scenarios quote its texts
 * in English, and this class finds out what a user of another language sees instead. So one set of
 * scenarios proves both languages, and quoting a text that no user can ever see is a mistake that shows.
 */
public final class Texts {
    private static final Pattern AMOUNT = Pattern.compile("([\\d,]+\\.\\d{2})( [A-Z]{3})?");

    private final Map<Language, Map<String, Template>> templates = new EnumMap<>(Language.class);

    /** @param dictionaries the texts of every language by their key, which is the same in all languages */
    public Texts(Map<Language, Map<String, String>> dictionaries) {
        dictionaries.forEach((language, texts) -> templates.put(
                language,
                texts.entrySet().stream().collect(toMap(Map.Entry::getKey, entry -> new Template(entry.getValue())))));
    }

    /** @param english a text as it is on the screen in English, with everything filled in */
    public String translate(String english, Language language) {
        var matches = matchesFor(english);
        if (matches.isEmpty()) {
            throw new IllegalArgumentException("The interface never says '" + english + "'.");
        }

        // "To wallet number" also fits "To {name}". The template with the fewest gaps is the one that is meant.
        var fewestGaps = matches.stream().mapToInt(Match::gaps).min().getAsInt();
        var translations = matches.stream()
                .filter(match -> match.gaps() == fewestGaps)
                .map(match -> translate(match, language))
                .distinct()
                .toList();
        if (translations.size() > 1) {
            throw new IllegalArgumentException(
                    "'" + english + "' means different things in different places: " + translations);
        }
        return translations.getFirst();
    }

    private List<Match> matchesFor(String english) {
        return templates.get(Language.EN).entrySet().stream()
                .flatMap(entry ->
                        entry.getValue().read(english).map(values -> new Match(entry.getKey(), values)).stream())
                .toList();
    }

    private String translate(Match match, Language language) {
        return templates
                .get(language)
                .get(match.key())
                .fill(gap -> localize(match.values().get(gap), language));
    }

    /**
     * Names stay as they are, but amounts are written differently in every language. And what fills a gap can be a text
     * itself, such as a reason.
     */
    private String localize(String value, Language language) {
        var amount = AMOUNT.matcher(value);
        if (amount.matches()) {
            var currency = amount.group(2) == null ? "" : amount.group(2);
            return language.format(Amounts.parse(amount.group(1))) + currency;
        }
        var isText = matchesFor(value).stream().anyMatch(match -> match.gaps() == 0);
        return isText ? translate(value, language) : value;
    }

    private record Match(String key, Map<String, String> values) {

        int gaps() {
            return values.size();
        }
    }
}
