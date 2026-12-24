CREATE TABLE idempotency_keys (
    user_id     uuid        NOT NULL REFERENCES users (id),
    key         text        NOT NULL,
    fingerprint text        NOT NULL,
    -- Null only while the transaction that owns the key is still running, so nobody else ever sees it.
    response    jsonb,
    created_at  timestamptz NOT NULL DEFAULT now(),

    PRIMARY KEY (user_id, key)
);
