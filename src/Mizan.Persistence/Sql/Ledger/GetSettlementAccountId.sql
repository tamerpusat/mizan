SELECT id
FROM accounts
WHERE kind = 'Settlement'
  AND currency = @Currency;
