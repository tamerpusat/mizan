-- Our accounts at the bank.
CREATE TABLE bank_accounts (
    currency         text           PRIMARY KEY,
    opened_at        timestamptz    NOT NULL,
    -- What the bank has booked on it in all, as far as it has arrived here, and in how many lines.
    balance          numeric(19, 2) NOT NULL DEFAULT 0,
    lines            bigint         NOT NULL DEFAULT 0,
    -- How far the newest statement goes, and how many lines there have to be until then.
    newest_until     timestamptz,
    newest_lines     bigint,
    -- What the ledger has booked before that has to be at the bank as well. Null until everything from a statement was there.
    known_until      timestamptz,
    -- All entries before this one are closed. It is a number and not a time, because whoever forges an entry can choose its
    -- time.
    first_open_entry bigint         NOT NULL
);

-- What is in the ledger already was booked before anybody thought of comparing it.
INSERT INTO bank_accounts (currency, opened_at, first_open_entry)
SELECT currency, now(), (SELECT coalesce(max(id), 0) + 1 FROM ledger_entries)
FROM accounts
WHERE kind = 'Settlement';

-- What the bank has booked on them.
CREATE TABLE bank_lines (
    currency  text           NOT NULL REFERENCES bank_accounts (currency),
    -- The number that the bank has given to it. So it is there once, however often the bank tells us.
    id        text           NOT NULL,
    -- The deposit or the withdrawal that it belongs to. What does not come from us, such as a fee, has one of its own.
    reference uuid           NOT NULL,
    amount    numeric(19, 2) NOT NULL CHECK (amount <> 0),
    booked_at timestamptz    NOT NULL,
    text      text,
    is_open   boolean        NOT NULL DEFAULT true,

    PRIMARY KEY (currency, id)
);

-- Both columns, although there is hardly ever a second currency. With the first one alone, PostgreSQL would also read all
-- lines in the currency for every payment, as long as it has not counted how many there are.
CREATE INDEX bank_lines_by_reference ON bank_lines (reference, currency);
CREATE INDEX bank_lines_that_are_open ON bank_lines (currency, reference) INCLUDE (amount) WHERE is_open;

-- When the books are closed, only this is carried forward: the payments about which the two do not say the same.
CREATE TABLE bank_open_items (
    currency  text NOT NULL REFERENCES bank_accounts (currency),
    reference uuid NOT NULL,

    PRIMARY KEY (currency, reference)
);

-- Why something is different. It only counts as long as the amounts are the ones that somebody has looked at. Whoever finds
-- out more later adds another one, and the latest is shown.
CREATE TABLE bank_explanations (
    id           bigint         GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    currency     text           NOT NULL REFERENCES bank_accounts (currency),
    reference    uuid           NOT NULL,
    at_bank      numeric(19, 2) NOT NULL,
    in_ledger    numeric(19, 2) NOT NULL,
    note         text           NOT NULL,
    explained_by uuid           NOT NULL REFERENCES users (id),
    explained_at timestamptz    NOT NULL
);

CREATE INDEX bank_explanations_by_reference ON bank_explanations (reference, id DESC);

-- What the ledger has booked with the bank, as the bank should have booked it.
CREATE VIEW bank_bookings AS
SELECT account.currency,
       entry.id AS entry_id,
       -- The bank knows a payout by the withdrawal that it belongs to.
       coalesce(booked.follow_up_of, booked.id) AS reference,
       -- What this account loses is what others have got, because the money has come to the bank.
       -entry.amount AS amount,
       entry.posted_at
FROM accounts AS account
JOIN ledger_entries AS entry ON entry.account_id = account.id
JOIN ledger_transactions AS booked ON booked.id = entry.transaction_id
WHERE account.kind = 'Settlement';

-- What the bank says and what the ledger says, side by side, for every payment that may be worth a look.
CREATE VIEW bank_comparison AS
SELECT payment.currency,
       payment.reference,
       coalesce(at_bank.amount, 0)                      AS at_bank,
       coalesce(in_ledger.amount, 0)                    AS in_ledger,
       coalesce(in_ledger.posted_at, at_bank.booked_at) AS happened_at,
       at_bank.text
FROM (
    -- Since the books were closed, the two have not written down the same.
    SELECT currency, reference
    FROM (
        SELECT currency, reference, sum(amount) AS amount
        FROM bank_lines
        WHERE is_open
        GROUP BY currency, reference
    ) AS line
    FULL JOIN (
        SELECT booking.currency, booking.reference, sum(booking.amount) AS amount
        FROM bank_accounts AS account
        JOIN bank_bookings AS booking
            ON booking.currency = account.currency
            AND booking.entry_id >= account.first_open_entry
        GROUP BY booking.currency, booking.reference
    ) AS booking USING (currency, reference)
    WHERE line.amount IS DISTINCT FROM booking.amount
    UNION
    SELECT currency, reference
    FROM bank_open_items
) AS payment
JOIN bank_accounts AS account USING (currency)
-- Now everything about these payments, also what is closed: the bank can take something back after weeks.
CROSS JOIN LATERAL (
    SELECT sum(amount) AS amount, min(booked_at) AS booked_at, min(text) AS text
    FROM bank_lines
    WHERE reference = payment.reference
      AND currency = payment.currency
) AS at_bank
CROSS JOIN LATERAL (
    -- As in the view above, which cannot use an index to find a single payment.
    SELECT -sum(entry.amount) AS amount, min(entry.posted_at) AS posted_at
    FROM (
        SELECT payment.reference AS id
        UNION ALL
        SELECT id FROM ledger_transactions WHERE follow_up_of = payment.reference
    ) AS booked
    JOIN ledger_entries AS entry ON entry.transaction_id = booked.id AND entry.currency = payment.currency
    JOIN accounts AS settlement ON settlement.id = entry.account_id AND settlement.kind = 'Settlement'
) AS in_ledger
-- What the ledger has booked later cannot be on a statement yet.
WHERE at_bank.amount IS NOT NULL
   OR in_ledger.posted_at < account.known_until;

-- Where the two do not say the same, with the explanation if there is one.
CREATE VIEW bank_differences AS
SELECT compared.*, explained.note
FROM bank_comparison AS compared
LEFT JOIN LATERAL (
    SELECT note
    FROM bank_explanations
    WHERE reference = compared.reference
      AND currency = compared.currency
      AND at_bank = compared.at_bank
      AND in_ledger = compared.in_ledger
    ORDER BY id DESC
    LIMIT 1
) AS explained ON true
WHERE compared.at_bank <> compared.in_ledger;
