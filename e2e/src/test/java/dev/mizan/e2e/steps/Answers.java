package dev.mizan.e2e.steps;

import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;

/** What the server says in the scenarios that compare pictures, so that there is always the same in them. */
final class Answers {

    private Answers() {}

    static String read(String name) {
        try (var content = Answers.class.getResourceAsStream("/answers/" + name + ".json")) {
            return new String(content.readAllBytes(), StandardCharsets.UTF_8);
        } catch (IOException e) {
            throw new UncheckedIOException(e);
        }
    }
}
