SELECT id, type, amount, currency, description, initiated_by, reversal_of, posted_at
FROM ledger_transactions
WHERE id = @Id;
