-- One statement on purpose: it sees a single snapshot of the database, so transfers that commit while
-- it runs cannot make the ledger look unbalanced.
WITH entry_totals AS (
    SELECT currency,
           coalesce(-sum(amount) FILTER (WHERE amount < 0), 0) AS debits,
           coalesce(sum(amount) FILTER (WHERE amount > 0), 0)  AS credits
    FROM ledger_entries
    GROUP BY currency
),
wallets AS (
    SELECT wallet.currency,
           wallet.balance,
           coalesce(sum(entry.amount), 0) AS sum_of_entries
    FROM accounts AS wallet
    LEFT JOIN ledger_entries AS entry ON entry.account_id = wallet.id
    WHERE wallet.kind = 'Wallet'
    GROUP BY wallet.id
),
wallet_totals AS (
    SELECT currency,
           sum(balance)                                       AS balances,
           count(*)                                           AS wallet_count,
           count(*) FILTER (WHERE balance <> sum_of_entries)  AS mismatches
    FROM wallets
    GROUP BY currency
),
in_transit_totals AS (
    SELECT currency, sum(amount) AS amount
    FROM ledger_entries
    WHERE account_id IN (SELECT id FROM accounts WHERE kind = 'InTransit')
    GROUP BY currency
)
SELECT settlement.currency,
       coalesce(entry_totals.debits, 0)::numeric(19, 2)    AS total_debits,
       coalesce(entry_totals.credits, 0)::numeric(19, 2)   AS total_credits,
       coalesce(wallet_totals.balances, 0)::numeric(19, 2) AS wallet_balances,
       coalesce(in_transit_totals.amount, 0)::numeric(19, 2) AS in_transit,
       coalesce(wallet_totals.wallet_count, 0)             AS wallet_count,
       coalesce(wallet_totals.mismatches, 0)               AS mismatched_wallets
FROM accounts AS settlement
LEFT JOIN entry_totals ON entry_totals.currency = settlement.currency
LEFT JOIN wallet_totals ON wallet_totals.currency = settlement.currency
LEFT JOIN in_transit_totals ON in_transit_totals.currency = settlement.currency
WHERE settlement.kind = 'Settlement'
-- The home currency first. The order never depends on the figures, so two printouts can be compared.
ORDER BY settlement.currency <> 'TRY', settlement.currency;
