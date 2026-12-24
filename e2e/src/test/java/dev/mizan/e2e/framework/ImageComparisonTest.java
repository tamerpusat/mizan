package dev.mizan.e2e.framework;

import static org.assertj.core.api.Assertions.assertThat;

import dev.mizan.e2e.visual.ImageComparison;
import java.awt.Color;
import java.awt.image.BufferedImage;
import org.testng.annotations.Test;

public class ImageComparisonTest {

    @Test
    public void equalPicturesHaveNoChanges() {
        assertThat(ImageComparison.compare(whitePicture(20, 10), whitePicture(20, 10))
                        .changedPixels())
                .isZero();
    }

    @Test
    public void everyChangedPixelIsCountedAndHighlighted() {
        var actual = whitePicture(20, 10);
        actual.setRGB(3, 4, Color.BLACK.getRGB());
        actual.setRGB(19, 9, Color.BLUE.getRGB());

        var diff = ImageComparison.compare(whitePicture(20, 10), actual);

        assertThat(diff.changedPixels()).isEqualTo(2);
        assertThat(diff.highlighted().getRGB(3, 4)).isEqualTo(Color.RED.getRGB());
        assertThat(diff.highlighted().getRGB(19, 9)).isEqualTo(Color.RED.getRGB());
        assertThat(diff.highlighted().getRGB(0, 0)).isNotEqualTo(Color.RED.getRGB());
    }

    @Test
    public void aShadeThatNobodyCanSeeIsNoChange() {
        var actual = whitePicture(20, 10);
        actual.setRGB(3, 4, new Color(255, 252, 255).getRGB());
        assertThat(ImageComparison.compare(whitePicture(20, 10), actual).changedPixels())
                .isZero();

        actual.setRGB(3, 4, new Color(255, 240, 255).getRGB());
        assertThat(ImageComparison.compare(whitePicture(20, 10), actual).changedPixels())
                .isOne();
    }

    @Test
    public void aPageThatHasBecomeLongerHasChanged() {
        assertThat(ImageComparison.compare(whitePicture(20, 10), whitePicture(20, 12))
                        .changedPixels())
                .isEqualTo(2 * 20);
        assertThat(ImageComparison.compare(whitePicture(20, 12), whitePicture(20, 10))
                        .changedPixels())
                .isEqualTo(2 * 20);
    }

    private static BufferedImage whitePicture(int width, int height) {
        var picture = new BufferedImage(width, height, BufferedImage.TYPE_INT_RGB);
        var pen = picture.createGraphics();
        pen.setColor(Color.WHITE);
        pen.fillRect(0, 0, width, height);
        pen.dispose();
        return picture;
    }
}
