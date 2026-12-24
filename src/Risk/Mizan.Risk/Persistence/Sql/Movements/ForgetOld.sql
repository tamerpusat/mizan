-- No rule looks back further than a day.
DELETE FROM movements
WHERE wallet_id = ANY (@WalletIds)
  AND occurred_at < @OccurredAt::timestamptz - interval '1 day';
