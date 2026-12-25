-- Money that has left a wallet, and that the bank has not paid out yet. One account per currency, like the one that stands
-- for the bank.
ALTER TABLE accounts
    DROP CONSTRAINT accounts_kind_check,
    DROP CONSTRAINT settlement_accounts_store_no_balance,
    ADD CONSTRAINT accounts_kind_check CHECK (kind IN ('Wallet', 'Settlement', 'InTransit')),
    -- A stored balance would be updated by every deposit and withdrawal, and make all of them wait for each other.
    ADD CONSTRAINT only_wallets_store_a_balance CHECK (
        kind = 'Wallet'
        OR num_nonnulls(owner_id, number, balance, daily_transfer_limit, status) = 0);

DROP INDEX one_settlement_account_per_currency;
CREATE UNIQUE INDEX one_house_account_per_currency ON accounts (kind, currency) WHERE kind <> 'Wallet';

INSERT INTO accounts (id, kind, currency, opened_at)
SELECT gen_random_uuid(), 'InTransit', currency, now()
FROM accounts
WHERE kind = 'Settlement';

-- A withdrawal is completed or returned later, just as a transfer can be reversed. The column stays UNIQUE: whatever the
-- application does, only one of these can happen, and only once.
ALTER TABLE ledger_transactions RENAME COLUMN reversal_of TO follow_up_of;
ALTER TABLE ledger_transactions RENAME CONSTRAINT ledger_transactions_reversal_of_key TO ledger_transactions_follow_up_of_key;
ALTER TABLE ledger_transactions
    DROP CONSTRAINT ledger_transactions_type_check,
    DROP CONSTRAINT ledger_transactions_check,
    ADD CONSTRAINT ledger_transactions_type_check CHECK (
        type IN ('Deposit', 'Transfer', 'Reversal', 'Withdrawal', 'Payout', 'Return')),
    ADD CONSTRAINT follow_ups_know_what_they_follow CHECK (
        (type IN ('Reversal', 'Payout', 'Return')) = (follow_up_of IS NOT NULL));
