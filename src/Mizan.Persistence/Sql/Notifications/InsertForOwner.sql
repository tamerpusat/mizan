INSERT INTO notifications (user_id, event_id, kind, amount, currency, counterparty, created_at)
SELECT wallet.owner_id, @EventId, @Kind, @Amount, @Currency, sender.full_name, @OccurredAt
FROM accounts AS wallet
LEFT JOIN accounts AS origin ON origin.id = @From
LEFT JOIN users AS sender ON sender.id = origin.owner_id
WHERE wallet.id = @WalletId
  AND wallet.owner_id IS NOT NULL
ON CONFLICT (event_id, user_id) DO NOTHING;
