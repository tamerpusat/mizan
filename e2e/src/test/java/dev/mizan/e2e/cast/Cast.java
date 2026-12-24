package dev.mizan.e2e.cast;

import dev.mizan.e2e.api.MizanApi;
import dev.mizan.e2e.config.Settings;
import java.util.Collection;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.UUID;
import lombok.RequiredArgsConstructor;

/**
 * Everyone who takes part in a scenario. Every scenario has a cast of its own, and the customers in it are
 * new to the system. That is why all scenarios can run at the same time, and as often as you like.
 */
@RequiredArgsConstructor
public final class Cast {
    public static final String OPERATOR = "the operator";

    private final Settings settings;
    private final MizanApi api;
    private final Map<String, Person> people = new LinkedHashMap<>();

    public Person called(String name) {
        return people.computeIfAbsent(name, newName -> newName.equals(OPERATOR) ? operator() : customer(newName));
    }

    public Collection<Person> everyone() {
        return people.values();
    }

    private Person customer(String name) {
        var email = "customer-" + UUID.randomUUID() + "@example.test";
        var password = "a long enough password";
        return new Person(settings, api, name, email, password, () -> api.register(name, email, password));
    }

    /** There is one operator, who exists from the start. */
    private Person operator() {
        var email = settings.operatorEmail();
        var password = settings.operatorPassword();
        return new Person(settings, api, OPERATOR, email, password, () -> api.signIn(email, password));
    }
}
