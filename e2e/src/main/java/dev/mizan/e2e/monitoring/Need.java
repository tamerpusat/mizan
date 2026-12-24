package dev.mizan.e2e.monitoring;

/**
 * Something that has to be measured so that a chart or an alert can say anything.
 *
 * @param purpose the title of the chart, or the name of the alert
 * @param series what it looks for, in the language of Prometheus
 */
public record Need(String purpose, String series) {}
