-- As with the payouts: several instances share the work, and none waits for another one.
UPDATE top_ups
SET next_step_at = @Until
WHERE id = (
    SELECT id
    FROM top_ups
    WHERE finished_at IS NULL
      AND next_step_at <= @Now
    ORDER BY next_step_at
    LIMIT 1
    FOR UPDATE SKIP LOCKED)
RETURNING id, trace_parent;
