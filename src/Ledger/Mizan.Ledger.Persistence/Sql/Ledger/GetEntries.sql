SELECT account_id, amount, balance_after
FROM ledger_entries
WHERE transaction_id = @TransactionId
ORDER BY id;
