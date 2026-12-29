SELECT difference.reference,
       difference.currency,
       difference.at_bank,
       difference.in_ledger,
       difference.happened_at,
       difference.text,
       wallet.number   AS wallet_number,
       owner.full_name AS owner_name,
       difference.at_bank = 0 AND difference.in_ledger > 0 AS is_missing_at_bank,
       difference.note
FROM bank_differences AS difference
LEFT JOIN ledger_entries AS entry
    ON entry.transaction_id = difference.reference
    AND entry.account_id IN (SELECT id FROM accounts WHERE kind = 'Wallet')
LEFT JOIN accounts AS wallet ON wallet.id = entry.account_id
LEFT JOIN users AS owner ON owner.id = wallet.owner_id
-- What is not explained first, because that is what somebody has to look at.
ORDER BY difference.note IS NOT NULL, difference.happened_at DESC
LIMIT @Limit;
