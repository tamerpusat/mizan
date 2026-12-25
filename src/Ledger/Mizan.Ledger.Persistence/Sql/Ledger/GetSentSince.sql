SELECT coalesce(-sum(entry.amount), 0)
FROM ledger_entries AS entry
JOIN ledger_transactions AS sent ON sent.id = entry.transaction_id
WHERE entry.account_id = @WalletId
  AND entry.posted_at >= @Since
  AND entry.amount < 0
  AND sent.type IN ('Transfer', 'Withdrawal')
  AND NOT EXISTS (
      SELECT 1
      FROM ledger_transactions AS follow_up
      WHERE follow_up.follow_up_of = sent.id
        AND follow_up.type IN ('Reversal', 'Return'));
