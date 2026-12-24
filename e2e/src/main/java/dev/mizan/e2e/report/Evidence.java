package dev.mizan.e2e.report;

import static io.qameta.allure.AttachmentOptions.withFileExtension;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.ObjectMapper;
import dev.mizan.e2e.visual.ImageDiff;
import io.qameta.allure.Allure;
import io.qameta.allure.util.PropertiesUtils;
import java.awt.image.BufferedImage;
import java.io.ByteArrayInputStream;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Base64;
import java.util.Map;
import java.util.Properties;
import javax.imageio.ImageIO;
import lombok.SneakyThrows;
import lombok.experimental.UtilityClass;

/** Puts what the tests have seen into the Allure report, so that a failure can be understood without a rerun. */
@UtilityClass
public class Evidence {
    private static final ObjectMapper JSON = new ObjectMapper();

    /** What the whole run is about. Allure shows it on the first page of the report. */
    @SneakyThrows(IOException.class)
    public void environment(Map<String, String> facts) {
        var results = Path.of(PropertiesUtils.loadAllureProperties().getProperty("allure.results.directory"));
        var environment = new Properties();
        environment.putAll(facts);

        Files.createDirectories(results);
        try (var file = Files.newBufferedWriter(results.resolve("environment.properties"))) {
            environment.store(file, null);
        }
    }

    public void screenshot(String name, byte[] png) {
        Allure.attachment(name, "image/png", new ByteArrayInputStream(png), withFileExtension("png"));
    }

    /** Allure shows this kind of attachment in a viewer that can fade from one picture to the other. */
    @SneakyThrows(JsonProcessingException.class)
    public void difference(String name, ImageDiff diff) {
        var pictures = JSON.writeValueAsString(Map.of(
                "expected", toDataUri(diff.expected()),
                "actual", toDataUri(diff.actual()),
                "diff", toDataUri(diff.highlighted())));
        Allure.attachment(name, "application/vnd.allure.image.diff", pictures, withFileExtension("imagediff"));
    }

    @SneakyThrows(IOException.class)
    private String toDataUri(BufferedImage picture) {
        var png = new ByteArrayOutputStream();
        ImageIO.write(picture, "png", png);
        return "data:image/png;base64," + Base64.getEncoder().encodeToString(png.toByteArray());
    }
}
