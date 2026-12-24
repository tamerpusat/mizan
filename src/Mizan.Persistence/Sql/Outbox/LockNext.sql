-- SKIP LOCKED lets several workers run side by side: each one takes a message that no other has.
SELECT id, type, payload, occurred_at, attempts, trace_parent
FROM outbox_messages
WHERE given_up_at IS NULL
  AND next_attempt_at <= @Now
ORDER BY occurred_at
LIMIT 1
FOR UPDATE SKIP LOCKED;
