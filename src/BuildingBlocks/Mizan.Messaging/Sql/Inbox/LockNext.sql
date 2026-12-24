-- SKIP LOCKED lets several instances work side by side: each one takes messages that no other has.
SELECT id, name, payload, occurred_at, trace_parent, attempts
FROM messaging.inbox
WHERE handled_at IS NULL
  AND given_up_at IS NULL
  AND next_attempt_at <= @Now
ORDER BY occurred_at
LIMIT @Limit
FOR UPDATE SKIP LOCKED;
