-- Events that still have to be handled. They are inserted by the transaction they report on, and
-- deleted by the transaction that handles them.
CREATE TABLE outbox_messages (
    id              uuid        PRIMARY KEY,
    type            text        NOT NULL,
    payload         jsonb       NOT NULL,
    occurred_at     timestamptz NOT NULL,
    attempts        int         NOT NULL DEFAULT 0,
    next_attempt_at timestamptz NOT NULL,
    last_error      text,
    -- Set when all attempts have failed. The message stays here until someone looks at it.
    given_up_at     timestamptz
);

CREATE INDEX outbox_messages_pending ON outbox_messages (occurred_at) WHERE given_up_at IS NULL;

-- What a customer should know about, as data. The sentence is written when it is read, in the reader's
-- language.
CREATE TABLE notifications (
    id           uuid           PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id      uuid           NOT NULL REFERENCES users (id),
    event_id     uuid           NOT NULL,
    kind         text           NOT NULL,
    amount       numeric(19, 2) NOT NULL CHECK (amount > 0),
    currency     text           NOT NULL,
    counterparty text,
    created_at   timestamptz    NOT NULL,

    -- An event may be delivered twice, but the user is told only once.
    UNIQUE (event_id, user_id)
);

CREATE INDEX notifications_by_user ON notifications (user_id, created_at DESC);
