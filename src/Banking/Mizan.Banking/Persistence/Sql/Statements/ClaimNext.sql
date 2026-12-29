-- As with the payouts, except that there is only one day at a time.
UPDATE bank_days
SET next_step_at = @Until
WHERE day = (
    SELECT day
    FROM bank_days
    WHERE next_step_at <= @Now
    FOR UPDATE SKIP LOCKED)
RETURNING day;
