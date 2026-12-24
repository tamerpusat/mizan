-- What an operator has to know about a wallet to look into it. The wallet itself is in the database of the ledger.
CREATE TABLE wallets (
    id         uuid PRIMARY KEY,
    number     text NOT NULL,
    owner_name text NOT NULL,
    currency   text NOT NULL
);

-- What a wallet has done lately. Every transfer is here twice: once for the wallet that has sent the money, and once for
-- the one that has received it.
CREATE TABLE movements (
    transaction_id  uuid           NOT NULL,
    wallet_id       uuid           NOT NULL REFERENCES wallets,
    other_wallet_id uuid           NOT NULL,
    -- Below zero if the wallet has sent it.
    amount          numeric(19, 2) NOT NULL CHECK (amount <> 0),
    occurred_at     timestamptz    NOT NULL,
    PRIMARY KEY (transaction_id, wallet_id)
);

CREATE INDEX movements_by_wallet ON movements (wallet_id, occurred_at);

CREATE TABLE cases (
    id         uuid        PRIMARY KEY,
    wallet_id  uuid        NOT NULL REFERENCES wallets,
    -- What has been found, and the figures that show it.
    pattern    text        NOT NULL,
    is_urgent  boolean     NOT NULL,
    received   numeric(19, 2),
    sent       numeric(19, 2),
    count      integer,
    opened_at  timestamptz NOT NULL,
    status     text        NOT NULL,
    -- An operator. They are a user of the ledger, so nothing here can refer to them.
    decided_by uuid,
    decided_at timestamptz,
    CHECK ((status = 'Open') = (decided_by IS NULL)),
    CHECK ((status = 'Open') = (decided_at IS NULL))
);

CREATE UNIQUE INDEX one_open_case_per_wallet ON cases (wallet_id) WHERE status = 'Open';
