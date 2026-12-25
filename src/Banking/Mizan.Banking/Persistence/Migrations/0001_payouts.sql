-- Money that the bank has to pay to a customer.
CREATE TABLE payouts (
    -- The withdrawal in the ledger, and at the same time the reference under which the bank knows the transfer.
    id             uuid           PRIMARY KEY,
    amount         numeric(19, 2) NOT NULL CHECK (amount > 0),
    currency       text           NOT NULL,
    iban           text           NOT NULL,
    recipient_name text           NOT NULL,
    requested_at   timestamptz    NOT NULL,
    status         text           NOT NULL CHECK (status IN ('Waiting', 'Accepted', 'Completed', 'Rejected')),
    -- Why the bank has rejected it.
    reason         text,
    -- How often in a row the bank did not answer.
    unanswered     integer        NOT NULL,
    -- When the bank has to be asked.
    next_step_at   timestamptz,
    finished_at    timestamptz,
    -- The trace in which somebody asked for the money, written as in the traceparent header of W3C Trace Context.
    trace_parent   text,

    CHECK ((status IN ('Completed', 'Rejected')) = (finished_at IS NOT NULL)),
    CHECK ((finished_at IS NULL) = (next_step_at IS NOT NULL))
);

CREATE INDEX payouts_to_serve ON payouts (next_step_at) WHERE finished_at IS NULL;
