-- SKIP LOCKED lets several workers run side by side: each one takes messages that no other has.
SELECT id, type, payload, occurred_at, attempts, trace_parent
FROM outbox_messages
WHERE given_up_at IS NULL
  AND next_attempt_at <= @Now
ORDER BY occurred_at
LIMIT @Limit
FOR UPDATE SKIP LOCKED;
