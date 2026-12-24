-- SKIP LOCKED lets several instances work side by side: each one takes messages that no other has.
SELECT id, name, payload, occurred_at, trace_parent
FROM messaging.outbox
WHERE returned_at IS NULL OR returned_at < @ReturnedBefore
ORDER BY id
LIMIT @Limit
FOR UPDATE SKIP LOCKED;
