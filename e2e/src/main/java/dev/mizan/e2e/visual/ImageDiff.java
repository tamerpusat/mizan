package dev.mizan.e2e.visual;

import java.awt.image.BufferedImage;

/** @param highlighted the actual picture in pale grey, with every pixel that has changed in red */
public record ImageDiff(BufferedImage expected, BufferedImage actual, BufferedImage highlighted, int changedPixels) {}
