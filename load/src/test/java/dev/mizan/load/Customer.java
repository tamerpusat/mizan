package dev.mizan.load;

import java.util.concurrent.atomic.AtomicInteger;

/**
 * Somebody with money, who remembers what they should have. In the end, that has to be exactly what the
 * application says.
 */
public record Customer(String token, String walletId, String walletNumber, AtomicInteger expectedBalance) {
    Customer(String token, String walletId, String walletNumber, int balance) {
        this(token, walletId, walletNumber, new AtomicInteger(balance));
    }
}
