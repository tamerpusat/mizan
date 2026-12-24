UPDATE accounts
SET balance = @Balance,
    status  = @Status
WHERE id = @Id
  AND kind = 'Wallet';
