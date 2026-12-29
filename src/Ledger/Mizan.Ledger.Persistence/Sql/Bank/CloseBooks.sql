-- What the two agree on need not be looked at again: only so does it not take longer every day to compare them. The rest is
-- carried forward. The last hour stays open, because somebody may still be writing something down.
WITH different AS (
    SELECT currency, reference
    FROM bank_differences
    WHERE currency = @Currency
),
carried_forward AS (
    INSERT INTO bank_open_items (currency, reference)
    SELECT currency, reference
    FROM different
    ON CONFLICT DO NOTHING
),
settled AS (
    DELETE FROM bank_open_items
    WHERE currency = @Currency
      AND reference NOT IN (SELECT reference FROM different)
),
closed AS (
    UPDATE bank_lines AS line
    SET is_open = false
    FROM bank_accounts AS account
    WHERE account.currency = @Currency
      AND line.currency = account.currency
      AND line.is_open
      AND line.booked_at < account.known_until - interval '1 hour'
)
UPDATE bank_accounts AS account
SET first_open_entry = coalesce(
    (
        -- Up to the last one that is old enough, unless there is one before it that is not.
        SELECT least(
            min(booking.entry_id) FILTER (WHERE booking.posted_at >= account.known_until - interval '1 hour'),
            max(booking.entry_id) FILTER (WHERE booking.posted_at < account.known_until - interval '1 hour') + 1)
        FROM bank_bookings AS booking
        WHERE booking.currency = account.currency
          AND booking.entry_id >= account.first_open_entry
    ),
    first_open_entry)
WHERE currency = @Currency;
