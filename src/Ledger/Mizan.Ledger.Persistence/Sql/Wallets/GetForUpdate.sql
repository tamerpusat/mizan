-- ORDER BY decides the order in which the rows are locked. Because it is the same for everyone, two
-- transactions can never each hold a lock that the other one is waiting for.
SELECT id, number, owner_id, currency, balance, daily_transfer_limit, status, opened_at
FROM accounts
WHERE id = ANY (@Ids)
  AND kind = 'Wallet'
ORDER BY id
FOR UPDATE;
