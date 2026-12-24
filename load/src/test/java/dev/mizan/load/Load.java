package dev.mizan.load;

import static io.gatling.javaapi.core.CoreDsl.constantUsersPerSec;
import static io.gatling.javaapi.core.CoreDsl.incrementUsersPerSec;
import static io.gatling.javaapi.core.CoreDsl.rampUsersPerSec;

import io.gatling.javaapi.core.OpenInjectionStep;
import java.time.Duration;
import java.util.Locale;

/**
 * How the payments arrive. They do so whether or not the earlier ones are done, as in real life: a slow
 * application does not make its customers come later.
 */
enum Load {
    /**
     * The same all the time, to see whether something piles up. It begins slowly, because in its first seconds this test
     * needs the processors itself: the JVM is still compiling it.
     */
    STEADY {
        @Override
        OpenInjectionStep[] payments(int perSecond, Duration time) {
            return new OpenInjectionStep[] {
                rampUsersPerSec(1).to(perSecond).during(Duration.ofSeconds(10)),
                constantUsersPerSec(perSecond).during(time)
            };
        }
    },

    /** More and more in ten steps, to see where it ends. */
    CLIMBING {
        private static final int STEPS = 10;

        @Override
        OpenInjectionStep[] payments(int perSecond, Duration time) {
            var step = (double) perSecond / STEPS;
            return new OpenInjectionStep[] {
                incrementUsersPerSec(step)
                        .times(STEPS)
                        .eachLevelLasting(time.dividedBy(STEPS))
                        .startingFrom(step)
            };
        }
    };

    abstract OpenInjectionStep[] payments(int perSecond, Duration time);

    static Load of(String name) {
        return valueOf(name.toUpperCase(Locale.ROOT));
    }
}
