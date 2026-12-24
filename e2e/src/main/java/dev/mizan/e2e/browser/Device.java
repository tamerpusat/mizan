package dev.mizan.e2e.browser;

import lombok.Getter;
import lombok.RequiredArgsConstructor;

/** The size of the screen that a person looks at. */
@Getter
@RequiredArgsConstructor
public enum Device {
    DESKTOP(1280, 900),
    PHONE(390, 844);

    private final int width;
    private final int height;
}
