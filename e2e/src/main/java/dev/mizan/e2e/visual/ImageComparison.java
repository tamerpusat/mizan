package dev.mizan.e2e.visual;

import java.awt.Color;
import java.awt.image.BufferedImage;
import lombok.experimental.UtilityClass;

/** Compares two pictures pixel by pixel. */
@UtilityClass
public class ImageComparison {
    /** How much a colour channel (0 to 255) may differ before a person could possibly see it. */
    private static final int TOLERANCE = 8;

    private static final int CHANGED = Color.RED.getRGB();

    public ImageDiff compare(BufferedImage expected, BufferedImage actual) {
        var width = Math.max(expected.getWidth(), actual.getWidth());
        var height = Math.max(expected.getHeight(), actual.getHeight());
        var highlighted = new BufferedImage(width, height, BufferedImage.TYPE_INT_RGB);
        var changedPixels = 0;

        for (var y = 0; y < height; y++) {
            for (var x = 0; x < width; x++) {
                var isSame = contains(expected, x, y)
                        && contains(actual, x, y)
                        && looksSame(expected.getRGB(x, y), actual.getRGB(x, y));
                highlighted.setRGB(x, y, isSame ? pale(actual.getRGB(x, y)) : CHANGED);
                changedPixels += isSame ? 0 : 1;
            }
        }
        return new ImageDiff(expected, actual, highlighted, changedPixels);
    }

    /** Pictures of different sizes are compared too: what only one of them has counts as changed. */
    private boolean contains(BufferedImage picture, int x, int y) {
        return x < picture.getWidth() && y < picture.getHeight();
    }

    private boolean looksSame(int one, int other) {
        return isClose(one >> 16, other >> 16) && isClose(one >> 8, other >> 8) && isClose(one, other);
    }

    private boolean isClose(int one, int other) {
        return Math.abs((one & 0xFF) - (other & 0xFF)) <= TOLERANCE;
    }

    private int pale(int rgb) {
        var colour = new Color(rgb);
        var brightness = (colour.getRed() + colour.getGreen() + colour.getBlue()) / 3;
        var grey = 255 - (255 - brightness) / 4;
        return new Color(grey, grey, grey).getRGB();
    }
}
