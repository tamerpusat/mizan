SELECT EXISTS (
    SELECT 1
    FROM ledger_transactions
    WHERE reversal_of = @Id);
