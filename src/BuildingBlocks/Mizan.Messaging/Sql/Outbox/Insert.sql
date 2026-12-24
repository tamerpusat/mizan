INSERT INTO messaging.outbox (id, name, payload, occurred_at, trace_parent)
VALUES (@Id, @Name, @Payload, @OccurredAt, @TraceParent);
