-- What a customer should know about, as data. The sentence is written when it is read, in the reader's language.
CREATE TABLE notifications (
    id           uuid           PRIMARY KEY,
    -- A user of the ledger. It is in another database, so nothing here can refer to it.
    user_id      uuid           NOT NULL,
    kind         text           NOT NULL,
    amount       numeric(19, 2) CHECK (amount > 0),
    currency     text           NOT NULL,
    counterparty text,
    created_at   timestamptz    NOT NULL
);

CREATE INDEX notifications_by_user ON notifications (user_id, created_at DESC, id DESC);
