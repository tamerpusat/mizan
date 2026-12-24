-- Everything the ledger can post to. A wallet belongs to a customer. A settlement account stands for
-- the outside world, and there is one per currency.
CREATE TABLE accounts (
    id                   uuid        PRIMARY KEY,
    kind                 text        NOT NULL CHECK (kind IN ('Wallet', 'Settlement')),
    currency             text        NOT NULL CHECK (currency ~ '^[A-Z]{3}$'),
    opened_at            timestamptz NOT NULL,

    -- Filled in for wallets only.
    owner_id             uuid           REFERENCES users (id),
    number               text           UNIQUE,
    balance              numeric(19, 2) CHECK (balance >= 0),
    daily_transfer_limit numeric(19, 2) CHECK (daily_transfer_limit >= 0),
    status               text           CHECK (status IN ('Active', 'Frozen')),

    -- Lets ledger_entries refer to an account together with its currency.
    UNIQUE (id, currency),

    CONSTRAINT wallets_are_complete CHECK (
        kind <> 'Wallet'
        OR num_nulls(owner_id, number, balance, daily_transfer_limit, status) = 0),

    -- A stored balance would be updated by every deposit, and make all deposits wait for each other.
    CONSTRAINT settlement_accounts_store_no_balance CHECK (
        kind <> 'Settlement'
        OR num_nonnulls(owner_id, number, balance, daily_transfer_limit, status) = 0)
);

CREATE UNIQUE INDEX one_wallet_per_owner_and_currency ON accounts (owner_id, currency) WHERE kind = 'Wallet';
CREATE UNIQUE INDEX one_settlement_account_per_currency ON accounts (currency) WHERE kind = 'Settlement';

INSERT INTO accounts (id, kind, currency, opened_at)
SELECT gen_random_uuid(), 'Settlement', currency, now()
FROM unnest(ARRAY['TRY', 'USD', 'EUR', 'GBP']) AS currency;
