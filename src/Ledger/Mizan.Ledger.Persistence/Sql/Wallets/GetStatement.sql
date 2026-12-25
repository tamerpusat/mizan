-- Pages are cut by entry id, not by OFFSET: the hundredth page costs as much as the first, and new
-- entries do not push old ones onto the next page.
SELECT entry.id AS entry_id,
       entry.transaction_id,
       posted.type,
       entry.amount,
       entry.balance_after,
       counterparty.full_name AS counterparty,
       posted.description,
       follow_up.type AS follow_up,
       entry.posted_at
FROM ledger_entries AS entry
JOIN ledger_transactions AS posted ON posted.id = entry.transaction_id
JOIN ledger_entries AS other_entry
     ON other_entry.transaction_id = entry.transaction_id
     AND other_entry.id <> entry.id
JOIN accounts AS other_account ON other_account.id = other_entry.account_id
LEFT JOIN users AS counterparty ON counterparty.id = other_account.owner_id
LEFT JOIN ledger_transactions AS follow_up ON follow_up.follow_up_of = posted.id
WHERE entry.account_id = @WalletId
  AND entry.id < @Before
ORDER BY entry.id DESC
LIMIT @Limit;
