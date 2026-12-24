package dev.mizan.e2e.pages;

import java.math.BigDecimal;

/** One entry in the history of a wallet. Money that left the wallet is negative. */
public record StatementLine(String title, String description, BigDecimal amount) {}
