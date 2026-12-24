-- ORDER BY decides the order in which the rows are locked. Because it is the same for everyone, two
-- transactions can never each hold a lock that the other one is waiting for.
SELECT wallet.id,
       wallet.number,
       wallet.owner_id,
       owner.full_name AS owner_name,
       wallet.currency,
       wallet.balance,
       wallet.daily_transfer_limit,
       wallet.status,
       wallet.frozen_for_case,
       wallet.risk_requested_at,
       wallet.opened_at
FROM accounts AS wallet
JOIN users AS owner ON owner.id = wallet.owner_id
WHERE wallet.id = ANY (@Ids)
  AND wallet.kind = 'Wallet'
ORDER BY wallet.id
FOR UPDATE OF wallet;
