SELECT coalesce(-sum(entry.amount), 0)
FROM ledger_entries AS entry
JOIN ledger_transactions AS sent ON sent.id = entry.transaction_id
WHERE entry.account_id = @WalletId
  AND entry.posted_at >= @Since
  AND entry.amount < 0
  AND sent.type = 'Transfer'
  AND NOT EXISTS (
      SELECT 1
      FROM ledger_transactions AS reversal
      WHERE reversal.reversal_of = sent.id);
