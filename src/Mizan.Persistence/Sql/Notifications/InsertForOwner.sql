INSERT INTO notifications (user_id, event_id, kind, amount, currency, counterparty, created_at)
SELECT owner_id, @EventId, @Kind, @Amount, @Currency, @Counterparty, @OccurredAt
FROM accounts
WHERE id = @WalletId
  AND owner_id IS NOT NULL
ON CONFLICT (event_id, user_id) DO NOTHING;
