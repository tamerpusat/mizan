package dev.mizan.e2e.visual;

import dev.mizan.e2e.config.Settings;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Locale;
import java.util.NoSuchElementException;
import javax.imageio.ImageIO;
import lombok.SneakyThrows;

/**
 * The pictures of the screens that somebody has approved. They are kept next to the tests, so a new look is
 * reviewed in a pull request like any other change.
 */
public final class Baselines {
    private final Path directory;

    public Baselines(Settings settings) {
        directory = Path.of(
                "src/test/resources/baselines",
                settings.browser().name().toLowerCase(Locale.ROOT),
                settings.language().code());
    }

    @SneakyThrows(IOException.class)
    public ImageDiff compare(String name, byte[] picture) {
        var approved = fileOf(name);
        if (Files.notExists(approved)) {
            throw new NoSuchElementException(
                    "There is no approved picture yet: " + approved + ". Take it with -Dbaselines.update=true.");
        }
        return ImageComparison.compare(
                ImageIO.read(approved.toFile()), ImageIO.read(new ByteArrayInputStream(picture)));
    }

    @SneakyThrows(IOException.class)
    public void approve(String name, byte[] picture) {
        Files.createDirectories(directory);
        Files.write(fileOf(name), picture);
    }

    private Path fileOf(String name) {
        return directory.resolve(name + ".png");
    }
}
