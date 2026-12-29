-- The days whose statement has to be fetched from the bank. Only one of them is not finished, and that is the last one.
CREATE TABLE bank_days (
    day          date        PRIMARY KEY,
    ends_at      timestamptz NOT NULL,
    -- How many lines there were on the days before, for every currency.
    lines_before jsonb       NOT NULL DEFAULT '{}',
    -- When the bank has to be asked. Null if it has said everything about this day.
    next_step_at timestamptz,
    requested_at timestamptz
);

CREATE UNIQUE INDEX one_day_at_a_time ON bank_days ((true)) WHERE next_step_at IS NOT NULL;

-- It begins today. The bank is in Istanbul.
INSERT INTO bank_days (day, ends_at, next_step_at)
SELECT today.day, (today.day + 1)::timestamp AT TIME ZONE 'Europe/Istanbul', now()
FROM (SELECT (now() AT TIME ZONE 'Europe/Istanbul')::date) AS today (day);
