INSERT INTO ledger_entries (transaction_id, account_id, currency, amount, balance_after, posted_at)
SELECT @TransactionId, entry.account_id, @Currency, entry.amount, entry.balance_after, @PostedAt
FROM unnest(@AccountIds::uuid[], @Amounts::numeric[], @BalancesAfter::numeric[])
     WITH ORDINALITY AS entry (account_id, amount, balance_after, position)
ORDER BY entry.position;
