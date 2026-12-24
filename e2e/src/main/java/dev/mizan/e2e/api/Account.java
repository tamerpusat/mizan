package dev.mizan.e2e.api;

/**
 * Someone who is signed in.
 *
 * @param session what the site remembers about them: the answer of the server, exactly as it came
 */
public record Account(String accessToken, String session) {}
