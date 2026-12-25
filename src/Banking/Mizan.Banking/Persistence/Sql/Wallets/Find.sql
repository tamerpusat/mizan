SELECT id, owner_id, currency, is_frozen
FROM wallets
WHERE id = @Id;
