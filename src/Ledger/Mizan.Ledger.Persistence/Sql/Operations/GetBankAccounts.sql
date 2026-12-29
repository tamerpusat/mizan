-- What the bank has is known. Only where the two differ, the ledger has something else.
SELECT account.currency,
       account.known_until,
       account.balance AS at_bank,
       (account.balance - coalesce(sum(difference.at_bank - difference.in_ledger), 0))::numeric(19, 2) AS in_ledger
FROM bank_accounts AS account
LEFT JOIN bank_differences AS difference ON difference.currency = account.currency
GROUP BY account.currency
-- In the same order as in the trial balance.
ORDER BY account.currency <> 'TRY', account.currency;
