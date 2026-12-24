UPDATE accounts
SET balance           = @Balance,
    status            = @Status,
    frozen_for_case   = @FrozenForCase,
    risk_requested_at = @RiskRequestedAt
WHERE id = @Id
  AND kind = 'Wallet';
