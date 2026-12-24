package dev.mizan.load;

import java.util.List;
import java.util.UUID;
import java.util.concurrent.ThreadLocalRandom;

public record Payment(Customer sender, Customer recipient, int amount, String idempotencyKey) {
    /** Any two of them, but never the same one twice. */
    static Payment among(List<Customer> customers, int amount) {
        var random = ThreadLocalRandom.current();
        var sender = random.nextInt(customers.size());
        var recipient = (sender + 1 + random.nextInt(customers.size() - 1)) % customers.size();
        return new Payment(
                customers.get(sender),
                customers.get(recipient),
                amount,
                UUID.randomUUID().toString());
    }

    void remember() {
        sender.expectedBalance().addAndGet(-amount);
        recipient.expectedBalance().addAndGet(amount);
    }
}
