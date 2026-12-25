SELECT id, type, amount, currency, description, initiated_by, follow_up_of, posted_at
FROM ledger_transactions
WHERE id = @Id;
