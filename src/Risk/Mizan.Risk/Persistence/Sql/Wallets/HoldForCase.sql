SELECT 1
FROM wallets
WHERE id = (SELECT wallet_id FROM cases WHERE id = @CaseId)
FOR UPDATE;
