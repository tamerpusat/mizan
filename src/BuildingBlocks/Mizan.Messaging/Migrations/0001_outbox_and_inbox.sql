CREATE SCHEMA messaging;

-- What this service still has to tell the others. A message is written by the transaction that it reports on, and
-- deleted as soon as the broker has confirmed that it has it. The ids begin with the time, so sorting by them
-- means sorting by age.
CREATE TABLE messaging.outbox (
    id           uuid        PRIMARY KEY,
    name         text        NOT NULL,
    payload      text        NOT NULL,
    occurred_at  timestamptz NOT NULL,
    -- The trace in which the message was sent, written as in the traceparent header of W3C Trace Context.
    trace_parent text,
    -- When the broker last gave the message back, because it has no queue for it.
    returned_at  timestamptz
);

-- What the others have told this service. The broker may deliver a message twice, and here it has one row. The row
-- stays for a while when the message has been handled, without its payload: then a second delivery is recognised.
CREATE TABLE messaging.inbox (
    id              uuid        PRIMARY KEY,
    name            text        NOT NULL,
    payload         text,
    occurred_at     timestamptz NOT NULL,
    trace_parent    text,
    received_at     timestamptz NOT NULL,
    attempts        int         NOT NULL DEFAULT 0,
    next_attempt_at timestamptz NOT NULL,
    last_error      text,
    -- Set when all attempts have failed. The message stays here until somebody looks at it.
    given_up_at     timestamptz,
    handled_at      timestamptz,

    CHECK (payload IS NOT NULL OR handled_at IS NOT NULL)
);

CREATE INDEX inbox_open ON messaging.inbox (occurred_at) WHERE handled_at IS NULL;
CREATE INDEX inbox_handled ON messaging.inbox (handled_at) WHERE handled_at IS NOT NULL;
