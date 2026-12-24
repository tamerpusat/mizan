-- Starts from the wallet's own entries, so the cost depends on the page and not on the size of the ledger.
SELECT posted.id AS transaction_id,
       posted.type,
       posted.amount,
       posted.currency,
       source.number AS from_number,
       destination.number AS to_number,
       posted.description,
       EXISTS (
           SELECT 1
           FROM ledger_transactions AS reversal
           WHERE reversal.reversal_of = posted.id) AS is_reversed,
       posted.posted_at
FROM ledger_entries AS entry
JOIN ledger_transactions AS posted ON posted.id = entry.transaction_id
JOIN ledger_entries AS debit ON debit.transaction_id = posted.id AND debit.amount < 0
JOIN accounts AS source ON source.id = debit.account_id
JOIN ledger_entries AS credit ON credit.transaction_id = posted.id AND credit.amount > 0
JOIN accounts AS destination ON destination.id = credit.account_id
WHERE entry.account_id = @WalletId
ORDER BY entry.id DESC
LIMIT @Limit;
