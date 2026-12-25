SELECT type
FROM ledger_transactions
WHERE follow_up_of = @Id;
