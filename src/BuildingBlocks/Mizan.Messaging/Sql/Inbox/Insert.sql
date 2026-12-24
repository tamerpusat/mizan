-- ORDER BY, because two instances may receive the same messages in a different order. Then neither of them can wait
-- for a row of the other.
INSERT INTO messaging.inbox (id, name, payload, occurred_at, trace_parent, received_at, next_attempt_at)
SELECT id, name, payload, occurred_at, trace_parent, @Now, @Now
FROM unnest(@Ids::uuid[], @Names::text[], @Payloads::text[], @OccurredAt::timestamptz[], @TraceParents::text[])
    AS message (id, name, payload, occurred_at, trace_parent)
ORDER BY id
ON CONFLICT (id) DO NOTHING;
