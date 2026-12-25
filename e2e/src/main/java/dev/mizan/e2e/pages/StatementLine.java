package dev.mizan.e2e.pages;

import java.math.BigDecimal;

/**
 * One entry in the history of a wallet.
 *
 * @param amount below zero if the money has left the wallet
 * @param progress what a bank has made of it so far, and empty if no bank is involved
 */
public record StatementLine(String title, String description, BigDecimal amount, String progress) {}
