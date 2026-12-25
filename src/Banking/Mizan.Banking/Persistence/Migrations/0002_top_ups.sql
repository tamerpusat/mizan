-- What has to be known here about the wallets in the ledger.
CREATE TABLE wallets (
    id        uuid        PRIMARY KEY,
    -- A user of the ledger. They are in another database, so nothing here can refer to them.
    owner_id  uuid        NOT NULL,
    currency  text        NOT NULL,
    is_frozen boolean     NOT NULL,
    -- When the latest news about the wallet happened.
    as_of     timestamptz NOT NULL
);

-- Money that a customer adds to a wallet by paying it at the bank.
CREATE TABLE top_ups (
    -- At the same time the reference under which the bank knows the payment, and the deposit in the ledger.
    id           uuid           PRIMARY KEY,
    wallet_id    uuid           NOT NULL REFERENCES wallets,
    owner_id     uuid           NOT NULL,
    amount       numeric(19, 2) NOT NULL CHECK (amount > 0),
    currency     text           NOT NULL,
    started_at   timestamptz    NOT NULL,
    status       text           NOT NULL CHECK (status IN ('Started', 'Paid', 'NotPaid')),
    -- When the bank has to be asked.
    next_step_at timestamptz,
    finished_at  timestamptz,
    -- The trace in which the customer has started it, written as in the traceparent header of W3C Trace Context.
    trace_parent text,

    CHECK ((status = 'Started') = (finished_at IS NULL)),
    CHECK ((finished_at IS NULL) = (next_step_at IS NOT NULL))
);

CREATE INDEX top_ups_to_ask_about ON top_ups (next_step_at) WHERE finished_at IS NULL;
