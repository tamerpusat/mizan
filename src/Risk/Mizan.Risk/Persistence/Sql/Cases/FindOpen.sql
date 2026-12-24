SELECT id, wallet_id, pattern, is_urgent, received, sent, count, opened_at, status, decided_by, decided_at
FROM cases
WHERE wallet_id = @WalletId
  AND status = 'Open';
