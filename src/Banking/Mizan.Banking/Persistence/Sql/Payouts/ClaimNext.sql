-- SKIP LOCKED, so that several instances can do this at the same moment and each of them gets another payout. If the one
-- that has got it dies, it is up for everybody again after the time has passed.
UPDATE payouts
SET next_step_at = @Until
WHERE id = (
    SELECT id
    FROM payouts
    WHERE finished_at IS NULL
      AND next_step_at <= @Now
    ORDER BY next_step_at
    LIMIT 1
    FOR UPDATE SKIP LOCKED)
RETURNING id, amount, currency, iban, recipient_name, trace_parent;
