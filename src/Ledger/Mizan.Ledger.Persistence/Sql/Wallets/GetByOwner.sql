SELECT id, number, currency, balance, daily_transfer_limit, status, opened_at
FROM accounts
WHERE owner_id = @OwnerId
  AND kind = 'Wallet'
ORDER BY opened_at;
